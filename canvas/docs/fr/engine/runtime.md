# Runtime (noyau)

Évalue les formules d'une app sur `RecalcEngine`, porte l'état d'une exécution, garde les valeurs des propriétés en cache avec leurs dépendances, exécute les fonctions canvas. `Runtime` est une classe `partial` : le noyau est ici, le reste dans [controls](controls.md), [tables](tables.md), [delegation](delegation.md), [connectors](connectors.md). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Execution/Runtime.cs` | état, évaluation, `InvokeAsync` (fonctions canvas à effets) |
| `Execution/Runtime.Recalc.cs` | réactivité : cellules, dépendances, invalidation, vérification |
| `Execution/Runtime.Publish.cs` | UI à l'écoute : lot publié après chaque action |
| `Execution/Runtime.Events.cs` | événements de l'UI : saisie, `OnChange`, clic, `resize` |
| `Execution/Runtime.Layout.cs` | dimensions de l'app : layout du `.msapr`, taille rapportée par l'hôte en Réactif (l'écran les suit par ses formules par défaut) ; hauteurs rendues des contrôles à `AutoHeight` (`MeasureAsync`) |
| `Execution/Lines.cs` | lignes d'une galerie : identités et positions |
| `Execution/Runtime.Functions.cs` | `InvokeMoreAsync` : autres fonctions canvas |
| `Execution/ControlRecord.cs` | valeur d'un contrôle dans les formules |
| `Execution/FormulaRewriter.cs` | réécritures avant exécution |

Le dispatch des propriétés (`PropertyAsync`, `ComputePropertyAsync`) et les clés de cellule (`KeyAsync`) sont dans `Execution/Runtime.Controls.cs` ([controls](controls.md)).

## Modèle d'exécution

- `RecalcEngine` **sans son recalcul** (pas de `SetFormula` : il ne connaît que des noms de premier niveau, sans ligne de galerie, instance de composant ni état des contrôles) : il n'expose que les fonctions implémentées. Les dépendances sont suivies par le runtime ([réactivité](#réactivité)).
- Chaque contrôle, écran et l'App est un `ControlRecord` (`RecordValue`) : `TryGetField` appelle `Runtime.PropertyAsync`.
- Types : ceux d'`AppTypes` ([typing](typing.md)), qui ajoute aussi à la config les fonctions d'exécution (`CanvasLibrary.AddRuntimeFunctions`) ; figés après construction, ils peuvent servir à plusieurs `Runtime` (`new Runtime(types, context)`). `Runtime` ajoute la transformation d'IR `Delegation`.
- `Runtime` implémente `ICanvasHost`, `IConnectorHost`, `ITracer`.

## RunContext

Réglages d'une exécution, fournis par [testing](testing.md) ou `Program` :

| Champ | Sens |
|---|---|
| `Data` | lignes de test par table (format de `ITableStore`) |
| `User` | champs de `User()` (`FullName`, `Email`, `Image`, `EntraObjectId`) |
| `Params` | valeurs de `Param(nom)` |
| `Store` | `Func<DataSource, ITableStore?>` : source des lignes ; absente, ou `null` pour une table : `MemoryStore` sur `Data` |
| `Connectors` | `IConnectorService` ; absent : `SimulatedConnectors.Empty` (tout appel en erreur) |
| `MediaUrl` | URL d'un média de l'app pour l'UI (une valeur d'`Image` qui nomme un média qui a des octets ; sans octets, blank) ; absente : le nom reste le nom |

## État

Réinitialisé par `Reset()` (à chaque cas de test) : valeurs en cache, `_globalValues` (variables, collections, tables), `_contextValues` (par écran), `_overrides` (valeurs saisies), historique de navigation, `CurrentScreen`, `Traces`, `Notifications`, `Launches`, `AssertFailures`, stockage `SaveData`, erreurs de sources, état des contrôles (`ResetControls`). Variables et collections vides, tables rechargées depuis leur source, horloge à 0.

`StartAsync()` : `App.OnStart`, écran de départ (`App.StartScreen`, sinon le premier), `OnVisible`. Renvoie le texte de l'erreur.

## Évaluation

`EvalAsync(owner, text, behavior, expected, locals?, rowScope = true)` :

1. Profondeur > `MaxDepth` (64) : erreur.
2. `locals` : à défaut, si la formule lit `ThisItem`, celui de la galerie / du formulaire de `owner` (`ItemScope`, ou `OuterScope` si `rowScope` est faux).
3. Compilation mise en cache, clé = écran, élément, comportement, type attendu, type des locals, texte (`Compile`) : `FormulaRewriter.Rewrite` → `CheckResult` (erreurs dans la langue de la session, `I18n.ErrorCulture`) → évaluateur, et atomes lus ([réactivité](#réactivité)). Formule invalide : erreur `formule invalide : …`.
4. `RuntimeConfig` : valeurs composées (locals, contexte de l'écran, globaux) ; services `ICanvasHost`, `IConnectorHost`, `ITracer`.
5. Formules nommées lues par la formule : recalculées avant, si elles ont été invalidées.
6. Écriture en échec non gérée dans une action de premier niveau : notification (`_notices`, première erreur seulement).
7. Fin d'une évaluation de premier niveau (une action) : `SettleAsync` ([réactivité](#réactivité)).

Littéral texte constant là où une énumération fermée est attendue : le libellé vide donne vide, un libellé qui nomme une option donne cette option — pas une erreur (défauts texte du catalogue relevés dans Studio : `""` des `BorderStyle`/`FontWeight`, `"no"`/`"yes"`/`"Reflow"` de `PowerAppsOneGrid` ; `Enum:Font` est du texte, voir [typing](typing.md)). Ceux du composant de code `BarcodeReader`, en minuscules ou en mots (`"solid"`, `"Select to scan"`) et en graisse CSS (`"600"`), donnent l'option de même nom sans casse ni espaces, la graisse par son poids (300 Lighter, 400 Normal, 600 Semibold, 700 Bold).

`owner = null` : script, sur l'écran courant.

## Propriétés d'un contrôle

`PropertyAsync(e, property, type)` : une cellule ([réactivité](#réactivité)), calculée par `ComputePropertyAsync`, premier cas qui s'applique :

1. propriété de composant (`ComponentPropertyAsync`)
2. timer (`TimerProperty`)
3. `App.ActiveScreen`, `Screen.Name`
4. galerie (`GalleryPropertyAsync`), formulaire (`FormPropertyAsync`), `Valid` d'une carte
5. liste de choix (`Selected`, `SelectedItems`, `SelectedText`)
6. valeur saisie (`_overrides`, clé par `KeyAsync`)
7. formule de la propriété (hors comportement)
8. sortie d'un contrôle de saisie → formule de l'entrée qui l'initialise (`Inputs`)
9. vide

Le résultat passe par `Coerce` : valeur simple → texte, record et table ramenés aux colonnes du type (`Conform` : nom, sinon nom d'affichage ; champs absents vides). Une valeur d'une propriété de type `Image` qui nomme un média de l'app est ensuite remplacée par l'URL que l'hôte lui donne (`RunContext.MediaUrl`), ou par blank si le média n'a pas de fichier : le moteur ne construit aucune URL.

## Réactivité

`Runtime.Recalc.cs`. Chaque propriété lue est une **cellule** : sa valeur est gardée avec ce qu'elle a lu ; une écriture invalide les cellules qui en dépendent, de proche en proche, et elles sont recalculées à leur prochaine lecture.

- **Clé d'une cellule** : celle d'une saisie (`KeyAsync` : `lblNom.Text#@2`, `cmpA/lblValeur.Text`, `cmpLigne/lblValeur.Text#@2` pour une instance dans une ligne de galerie ; ligne de galerie = identité de son enregistrement, qui garde son nom quand sa position change), c'est-à-dire son contexte d'évaluation. Une cellule n'est calculée qu'avec les lignes des galeries qui l'englobent (`ScopedRows`) : un contrôle d'une autre galerie y vaut celui de sa ligne sélectionnée. Formule évaluée sans conversion (`Items`, `Item`, `Default`, `DefaultMode`) : `FormulaCellAsync`, clé préfixée de `=`.
- **Atomes** (ce qu'une cellule peut lire, `Track` à la lecture, `Invalidate` à l'écriture) :

| Atome | Lu par | Écrit par |
|---|---|---|
| clé d'une cellule | `PropertyAsync`, `FormulaCellAsync` | invalidation de ce qu'elle a lu |
| `v:<nom>` | formule qui cite la variable, la collection, la table, la formule nommée (relevé à la compilation, corps des fonctions utilisateur compris) ; lookups et relations (`CurrentRows`) | `__Set`, écritures de `Collection` et `SourceTable` (`Refresh` compris), formule nommée recalculée |
| `c:<écran>.<nom>` | formule qui cite la variable de contexte | `UpdateContext`, `Navigate` |
| `i:<clé>`, `i:<contrôle>` | valeur saisie ; `Unsaved` d'un formulaire | `SetProperty`, `Reset` |
| `s:<galerie>` | ligne sélectionnée | `Select`, `Reset` |
| `w:<clé de lignes>` | `VisibleIndex` | `ViewportAsync`, rechargement d'une galerie paginée (`ResetWindow`) |
| `p:<galerie>` | lignes chargées d'une galerie paginée | `LoadMore` (fenêtre approchant de la fin, `ViewportAsync`) ; rechargement (nouvelle valeur de `Items`) |
| `f:<formulaire>` | mode, enregistrement, erreur | `SubmitForm`, `NewForm`… |
| `t:<timer>` | `Value` | avancée des timers, `Reset` |
| `e:<table>` | `Errors` | écriture en échec ou réussie, `Revert` |
| `screen` | `App.ActiveScreen`, formules de l'App | `Navigate`, `Back` |
| `h:<clé de Height>` | `Height` d'un contrôle à `AutoHeight` vrai | `MeasureAsync` (hauteur rendue rapportée par l'hôte) |
| `layout` | dimensions de l'app (`Runtime.Layout`), dont celles de l'écran dépendent par ses formules par défaut | `ResizeAsync` (taille rapportée par l'hôte, en Réactif) |

- **Défauts constants** : un défaut du catalogue qui ne cite ni `Self`, `Parent`, `ThisItem`, élément, variable ou objet global, ni fonction volatile (`Now`, `Rand`, `User`…) vaut la même chose partout (`4`, `RGBA(0, 0, 0, 0)`, `Align.Left`). Calculé une fois par type et texte (`ConstantAsync`), partagé par toutes les cellules (valeurs simples seulement). Les défauts du catalogue font l'essentiel des évaluations d'un écran.
- **Formules nommées** : cellules `v:<nom>`, dont la valeur est rangée dans la variable que lit le moteur ; recalculées avant toute formule qui les cite, si elles sont invalidées.
- **Variable** (`Set`, `UpdateContext`) : une table y est une copie qui porte l'atome de la variable (`Stored`).
- Une valeur ne dépend que de ses lectures : `Now()`, `Rand()` et les appels de connecteur sont recalculés quand une lecture change, comme dans Power Apps.

**Fin d'une action** (`SettleAsync`) : après une évaluation de premier niveau, `StartAsync` et `AdvanceTimersAsync`.

- `Verify` : chaque cellule en cache est recalculée sans cache dans son contexte et comparée ; la publication incrémentale est comparée à celle de tout l'écran (publiée même sans UI). Un écart (dépendance oubliée) va dans `Inconsistencies`.
- `Evaluations` : nombre de formules évaluées (coût d'une action).

## Publication

`Runtime.Publish.cs`. `OnUpdate(Publication)` : l'UI à l'écoute reçoit un lot par action, rien si rien n'a changé. Format sur le fil : [protocole](../protocol.md).

- `Screen` : nouvel écran (ou UI branchée en cours), le lot porte alors tout l'écran ; `Rows` : identités des lignes de chaque galerie et de chaque liste dans l'ordre de `Items` (clé : galerie et lignes englobantes, `galSous#@1` ; liste : comme ses propriétés, sans propriété) ; `Selected` : identités des lignes sélectionnées (`SelectedIdsAsync` ; liste : lignes de `Items` de même valeur) ; `Props` : valeurs, par clé de cellule.
- Propriétés publiées : celles qui se rendent, de l'App et de l'écran courant ; pas les records et tables (`Items`, `Selected`, `AllItems` d'une galerie, `Item` d'un formulaire), sauf `Items` d'une liste (sa sélection : `Selected`). Contrôles de galerie ligne par ligne ; propriétés d'une galerie hors de ses lignes (`OutsideRows` : `Items`, `Default`, formule sans `ThisItem`) ou par ligne ; contrôles d'un composant par instance.
- Chaque valeur publiée (`Spot`) garde sa cellule et son contexte (lignes englobantes par identité, instances) : après une action, seules celles dont la cellule a été invalidée sont relues (sans cellule : toujours), pas tout l'écran. Lignes d'abord : une ligne disparue emporte ses valeurs, une ligne entrée dans la fenêtre est parcourue. Valeur envoyée si sa forme textuelle (`Canonical`) change.
- Contrôle de galerie (y compris d'un composant dans une ligne) : propriété sans formule de l'app, au défaut constant ou sans défaut (`IsFixed`) : publiée une fois, sans ligne, jamais relue ; propriété dont la formule ne lit ni `ThisItem`, ni `Parent`, ni un contrôle des mêmes lignes, ni une fonction volatile, ni le composant (`RowIndependent`, `Self.X` si `X` l'est aussi) : une cellule pour le modèle (`≡lblNom.Color`), publiée sans ligne. Seules les sorties des contrôles de saisie se saisissent (`InputAsync`) : ces valeurs ne peuvent pas être remplacées par une saisie.
- Fenêtre d'une galerie (`ViewportAsync(clé, début, nombre)`, `DefaultWindow` = 50 lignes) : les identités des lignes chargées sont publiées, les valeurs des lignes de la fenêtre seulement. Galerie sur une table : la fenêtre qui approche de la fin charge un paquet de plus ; une écriture, un `Refresh` ou une requête changée rechargent une galerie non triée — chargement à 100 et fenêtre au début (`ResetWindow`) ; une galerie triée garde ses lignes, rien ne le dit à l'UI (galeries non rendues) ([controls](controls.md#galeries)).

## Événements de l'UI

`Runtime.Events.cs`. `InputAsync(cible, valeur)` (saisie seule, sortie d'un contrôle de saisie), `ChangeAsync(cible)` (`OnChange`, puis `OnCheck` / `OnUncheck`), `SelectAsync(cible)` (`OnSelect` ; galerie : sélection de la ligne ; contrôle d'une ligne, ou d'un composant dans une ligne : sélectionne aussi la ligne), `PickAsync(cible, identités)` (choix dans une liste, puis `OnChange` si la sélection a changé). Cible : contrôle ou propriété, instance et identités des lignes englobantes, de l'externe à l'interne (`cmpA/txtNom.Text#@3`, `btnOk#@3`, `galItems#@3`). Chacun est une action : un lot publié à la fin. Renvoie l'erreur (cible ou ligne inconnue, formule en échec).

## Fonctions canvas

`InvokeAsync(name, args, returnType)` : fonctions d'état et de navigation, dans `Runtime.cs` :

| Fonction | Effet |
|---|---|
| `Select` | [controls](controls.md#galeries) |
| `__Set` | écrit la variable (valeur coercée au type de la variable) |
| `SetProperty` | valeur saisie + `OnChange` ([controls](controls.md#saisie)) |
| `Reset` | contrôle ou composant |
| `SubmitForm`, `NewForm`, `EditForm`, `ViewForm`, `ResetForm` | [controls](controls.md#formulaires) |
| `Comp.Fn` | fonction de composant ([controls](controls.md#composants)) |
| `Navigate`, `Back` | `OnHidden`, historique, contexte, `OnVisible`, timers |
| `UpdateContext` | contexte de l'écran en cours |
| `Notify`, `Assert` | `Notifications`, `AssertFailures` |
| `SetFocus` | cible publiée dans le lot (`focus`) quand le contrôle peut recevoir le focus : `TabIndex` publié à 0 ou plus, écran courant, pas une galerie ni un contrôle de modèle hors de sa ligne ; sinon sans effet, sans erreur ([support](../support.md#focus-et-noms-accessibles)) |
| `Copy`, `Download`, `Print` | effet publié dans le lot (`Publication.Effects`, champ `effects`), joué par l'UI |
| `Concurrent`, `Exit`, `RequestHide`, `Enable`, `Disable` | sans effet |

`InvokeMoreAsync` (`Runtime.Functions.cs`) :

| Fonctions | Détail |
|---|---|
| `__Track` | note les erreurs d'écriture ([tables](tables.md#erreurs-décriture)) |
| `Remove`, `RemoveIf`, `UpdateIf`, `Update`, `GroupBy`, `Ungroup` | [tables](tables.md#modifications) |
| `Relate`, `Unrelate`, `Validate`, `Defaults` | [tables](tables.md) |
| `Errors`, `Revert`, `DataSourceInfo`, `RecordInfo` | [tables](tables.md#erreurs-décriture) |
| `User`, `Param` | d'après `RunContext` |
| `Launch` | URL construite (`LaunchUrl` : paramètres encodés en requête), notée dans `Launches` et publiée en effet `launch` |
| `SaveData`, `LoadData`, `ClearData` | stockage en mémoire, propre au cas ; effets `save` / `clear` pour l'UI, `Restore` avant le démarrage (données gardées par le navigateur, relues par `LoadData` au type de la collection) |
| `Choices` | valeurs de l'option set |
| `HashTags` | `#` + lettres, chiffres, `_`, symboles monétaires (au moins une lettre ou un chiffre) |

Autre fonction canvas : erreur `non pris en charge par le runtime`. `Trace` : `ITracer.LogAsync` → `Traces`.

## FormulaRewriter

Réécrit le texte avant la liaison, par éditions sur les spans de l'arbre :

| Source | Réécriture |
|---|---|
| `Self`, `Parent` | nom du contrôle |
| `SetProperty(Ctrl.Prop, v)` | cible en texte |
| `Set(v, x)` (v global) | `__Set("v", x)` |
| `Filter(T, c1, c2…)` | `Filter(T, (c1) && (c2))` |
| `Choices(T.Col)` | `Choices(ShowColumns(T, Col))` |
| `Patch`, `Collect`, `Update`, `UpdateIf` sur une table | `__Track("T", "Patch", …)` (`UpdateIf` → `Patch`) |
| `Patch(T, Galerie.Selected, …)`, `Collect(T, Galerie.Selected…)` | `Galerie.__Row` (ligne sans les contrôles du modèle) ; `Collect` dans une collection qui a les colonnes des contrôles : `Galerie.__Copy` (valeurs des contrôles copiées) |
| comparaison de contrôles, d'écrans, `App.ActiveScreen` | comparaison de leurs noms |

`RewriteNames` : prédicats (élément, table, variable globale, galerie, collection qui a les colonnes des contrôles d'une galerie) fournis par `Runtime`.

## ControlRecord

`RecordValue` d'un `Element` ; `ToObject()` = nom de l'élément (comparaison de contrôles).

## Étendre

- Fonction canvas : signature dans `CanvasLibrary`, effet dans `InvokeAsync` (état, navigation) ou `InvokeMoreAsync` (reste). Hors des deux : « non pris en charge ».
- Propriété calculée : nouveau cas dans `ComputePropertyAsync`, avant la valeur saisie.
- Réécriture : edit dans `FormulaRewriter.Rewrite` + collecte dans `Collector`.
- Réglage d'exécution : champ de `RunContext`, rempli par `TestLoader` ou `Program`.
- État par cas : à vider dans `Reset()`.
- État lu par une propriété : un atome, `Track` à la lecture, `Invalidate` à chaque écriture ; `CacheMatchesFullEvaluation` signale un oubli.
