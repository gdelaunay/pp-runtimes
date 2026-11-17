# Typage

Ce que Studio ajoute au moteur Power Fx, et l'inférence des types d'une app. Sert au typage ; l'exécution passe par le moteur standard ([runtime](runtime.md)). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Typing/AppTypes.cs` | inférence des types, symboles de l'app |
| `Typing/CanvasLibrary.cs` | fonctions canvas, enums, objets globaux, fonctions du runtime |
| `Typing/StudioEngine.cs` | moteur aux règles de Studio : `Self`, `Parent`, `Filter` multi-conditions, `Distinct` |
| `Typing/Types.cs` | types du modèle → types Power Fx |
| `Typing/ConnectorFunction.cs` | opérations de connecteur → fonctions ([connectors](connectors.md)) |

## AppTypes

`new AppTypes(app, scripts?)`. `Script(Text, Locals?)` : formule hors élément (étape de test, propriété de `_app.yaml`) ; `Locals` : enregistrements propres (`TestCaseResult`…).

**Construction** :

1. `PowerFxConfig(Features.PowerFxV1)` + `Set`, mutation, RegEx, JSON, `ParseJSON`.
2. Enums : `CanvasLibrary.Enums` ∪ enums du catalogue, hors enums du moteur ; puis choix Dataverse (`app.Data.OptionSets`, `Types.MakeOptionSet`).
3. Tables : `Types.DataSources`. Sources sans type et contrôles hors catalogue : noms opaques (`_opaque`).
4. Fonctions : `CanvasLibrary.AddFunctions`, opérations des connecteurs (`ConnectorFunction.Create`), fonctions des composants (`ComponentFunctionInfo`, dans l'espace de noms de la définition et/ou de l'instance selon `FunctionScope`), types et fonctions utilisateur de `App.Formulas` (`Type(...)`, UDF).
5. Inférence : au plus `MaxPasses = 5` passes (`Infer`), arrêt dès qu'aucun type ne change.
6. `Globals` et `Contexts` finaux.

Figé après construction : le runtime de dev partage les types d'une app entre ses sessions, qui les lisent en parallèle.

**Sorties** : `Config`, `Globals` (`SymbolTable` : fonctions et objets globaux, tables, éléments, formules nommées, variables, collections ; un élément y porte ses propriétés lisibles en formule), `Properties` (toutes les propriétés de chaque élément, que le runtime évalue et publie, dont celles illisibles en formule : `TemplateSize` d'une galerie…), `Contexts` (variables de contexte par écran), `Tables`, `NamedFormulas` (nom, texte, dans l'ordre), `UserFunctions` (corps des fonctions utilisateur, dont le runtime relève les lectures), `ItemsOf(nom)` (type des lignes d'une galerie ou d'un formulaire), `TemplateControls(galerie)` (contrôles de son modèle).

**Inférence** (`Infer`) : chaque formule est vérifiée (`Check`) dans sa portée ; les types sont déduits des appels de formules d'action :

| Appel | Déduit |
|---|---|
| `Set(v, x)` | variable globale `v` |
| `UpdateContext({…})`, `Navigate(écran, _, {…})` | variables de contexte de l'écran |
| `Collect`, `ClearCollect` (hors table de l'app) | collection (valeur → ligne ; record → table ; scalaire → colonne `Value`) |
| formule nommée (`App.Formulas`) | type de la formule |
| propriété « Table » ou « Record » nu du catalogue (`Items`, `Default`…), formule ou défaut | type de la propriété ; `Items`/`DataSource` : type des lignes (`ThisItem`) |

`Merge` : premier type conservé, puis union des colonnes (records, tables) si le genre est identique. Un nom sans type connu est différé (`Deferred`) pendant l'inférence, exclu à la fin. Une propriété « Table »/« Record » nu sans type inféré est absente du record pendant l'inférence si une formule peut encore le donner (une lecture ne fige pas un type en aval), opaque sinon. `Known` exclut erreur, inconnu, `Blank()`.

**Portée d'une formule** (`Scope`) : paramètres (corps de fonction de composant), `Locals`, `ThisItem` (+ `IsSelected` pour une galerie), contexte de l'écran, globaux. `Self` / `Parent` : `StudioEngine.SelfType` / `ParentType`.

**`Record(e)`** : record d'un élément = ses `Props` typées ; `Selected`, `LastSubmit`, `Updates` = ligne des `Items` (`Selected` d'une galerie : + contrôles du modèle, `TemplateControls`) ; `__Row` d'une galerie = ligne seule, `__Copy` = type de `Selected` ; `SelectedItems`, `AllItems` = table ; `App.ActiveScreen` = record de l'écran + `Name`.

## CanvasLibrary

Fonctions canvas déclarées par une table `Functions` : `(Nom, Min, Max, Ret, Behavior, Args)`. Sont ajoutées celles que le moteur ne connaît pas (`Remove` du moteur est retiré et remplacé).

Codes d'`Args` (un par position, le dernier vaut pour les suivants) :

| Code | Argument |
|---|---|
| `C` | contrôle ou écran |
| `R` | record |
| `T` / `M` | table / table modifiée (1er argument, copie à l'écriture) |
| `S` | valeur simple |
| `B` | booléen |
| `L` | condition ou valeur évaluée par ligne de la table du 1er argument |
| `I` | nom de colonne en identifiant (passé en texte) |
| `P` | colonne de la table du 1er argument en identifiant, sinon record |
| `V` | record ou texte (`Validate`) |
| `*` | non vérifié |

`Ret` : `Bool`, `Text`, `Untyped`, `UntypedTable`, `TextTable`, `UserRecord`, `RowOfArg0`, `ChoicesOfArg0`, `SameAsArg0`, `SameAsLast`, `ErrorsOfArg0`, `InfoOfArg1`, `GroupedArg0`, `UngroupedArg0`.

`CanvasFunction.CheckTypes` vérifie la position de chaque argument et calcule le type de retour (`GroupBy`, `Ungroup`, `Validate`, `Errors`, `DataSourceInfo`, `Choices` ont des règles propres). `InvokeAsync` délègue à `ICanvasHost`.

Autres éléments : `Enums` (enums canvas absents du catalogue), `AddGlobals` (`Location`, `Connection`, `Acceleration`, `Compass`, `Host`), `UserRecord`, `Texts()`, `AddRuntimeFunctions` (`__Set`, `__Track`, `__Validate`, `Calendar.*`, `Clock.*`).

## StudioEngine

`Engine` dont `CreateResolver` expose `Self` et `Parent` (`CurrentControl`), et dont les fonctions intégrées remplacent `Filter` par `CanvasFilter` (n conditions booléennes) et ajoutent `Distinct`. `Current`, `SelfType`, `ParentType` : portée de la formule en cours (une à la fois).

## Types

- `Property(type, enums)` : type catalogue → `FormulaType` ; `Theme` : thème moderne ; `Enum:Font` → texte (la valeur du thème est une liste CSS, voir [support](../support.md#navigation-et-app)) ; inconnu : `Opaque` (`UntypedObject`). `Table` et `Record` sans colonnes tombent dans ce repli, mais leur schéma vient des données de l'app, pas du contrôle (`ModernCombobox.Items` vaut `ComboBoxSample` par défaut et une table Dataverse dans une vraie app) : `AppTypes` infère le type de leur formule (ou de leur défaut catalogue) et le déclare à la place du repli (`TableProperty`), pour les 71 propriétés `Table` et 82 `Record` du catalogue. Sans type inféré, le repli opaque reste — une formule qui n'y entre pas part en erreur publiée.
- `ThemeValue(theme)` : les valeurs d'un thème moderne — rampe de 16 teintes par `BrandPalette.Ramp` (port du calcul du Theme Designer de Fluent UI v9, table d'ancrage de luminance embarquée dans `reference/hue-snapping.json` ; verrou de la couleur principale : mélange à noir et blanc par pas de 10 % ; teintes retouchées de l'archive appliquées sur la rampe calculée), `PrimaryForeground` choisi au contraste, police : la liste CSS de l'archive, en texte. Le calcul et ces mécanismes : [calcul du thème Fluent](../fluent-theme-calcul.md).
- `MakeOptionSet(nom, valeurs, boolean?)` : option set (`BooleanOptionSet` : convertible en booléen).
- `DataSources(sources, optionSets)` : table typée par source, noms d'affichage. Lookups et relations 1-N suivis sur `LinkDepth = 4` niveaux ; types construits d'avance (les types paresseux font boucler `Patch`). Lien vers une table absente ou polymorphe : record ou table vide.
- Colonne → type : `Image` (`Full`, `Value`), `File` (`FileName`, `Value`), `Choice` → option set, `Choices` → table de `Value`, `Record` / `Table` → d'après `Fields`.

## Étendre

- Nouvelle fonction canvas : une ligne dans `CanvasLibrary.Functions` ; règles de type spécifiques dans `CanvasFunction.CheckTypes` ; effet dans le runtime ([runtime](runtime.md)).
- Nouvel enum : `CanvasLibrary.Enums` (ou catalogue).
- Nouveau type de colonne : `Types.Record`.
- Nouvel objet global : `CanvasLibrary.AddGlobals` (type) et lecture dans le runtime.
