# Contrôles

Comportement des contrôles : saisie, listes de choix, galeries, formulaires, composants locaux, timers. Parties de `Runtime` (`partial`), appelées par `ComputePropertyAsync` ([runtime](runtime.md)). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Runtime.Controls.cs` | dispatch des propriétés (`PropertyAsync`, `ComputePropertyAsync`, `Media`), clés de cellule (`KeyAsync`), focus (`RequestFocusAsync`) ; saisie, listes de choix, `SetProperty`, `Reset` ; lignes et pagination des galeries (`LinesAsync`, `Paged`, `Sorted`, `LoadMore`) |
| `Runtime.Galleries.cs` | ligne courante, identités de lignes (`RowId`), `ThisItem`, `Selected`, `Select` |
| `Runtime.Forms.cs` | mode, cartes, validation, `SubmitForm` |
| `Runtime.Components.cs` | composants locaux |
| `Runtime.Timers.cs` | horloge virtuelle, timers |
| `Runtime.Playback.cs` | lecteurs `Audio`/`Video` : état rapporté par le navigateur (`Time`, `Duration`, `Paused`), `OnStart`/`OnPause`/`OnEnd` |
| `Runtime.Charts.cs` | graphiques : clic rapporté par le navigateur (`ChartAsync`) → `Selected`, `SelectedItems`, `OnSelect` ; colonnes `Items.*` projetées au chargement (`AppLoader.ChartItems` : `__Labels`, `__SeriesN`, `SeriesLabels`) |

## Saisie

Table `Inputs` : contrôle (type catalogue) → (sortie, entrée qui l'initialise). Ex. `ModernTextInput` : `Text` ← `Default` ; `ModernDatePicker` : `SelectedDate` ← `DefaultDate`. La sortie vaut la valeur saisie (`_overrides`), sinon la formule de l'entrée.

`SetPropertyAsync("Ctrl.Prop", v)` : range la valeur saisie (`SetInputAsync`), puis joue `OnChange` (`OnCheck` / `OnUncheck` pour un booléen). Une saisie garde l'entrée du moment (`_entries`) : si l'entrée a changé, la sortie vaut l'entrée et la saisie est effacée (`InputOrNewEntryAsync`, à la lecture, et en fin d'action pour toutes les saisies : `SettleInputsAsync`). `OnChange` venu de l'UI (`ChangeAsync`) : seulement si la sortie diffère de celle du dernier `OnChange` (`_committed`), sinon de l'entrée. `ResetControl` : efface les saisies du contrôle ; galerie : sélection par défaut ; timer : arrêt, `Value` à 0.

**Clé d'une saisie** (`KeyAsync`, aussi clé d'une cellule : [runtime](runtime.md#réactivité)) : `Contrôle.Propriété`, suffixée de l'identité des lignes des galeries qui l'englobent (`RowId` : `#@3`, `#pptst_ppprojetid=<guid>`, `#@3#@1` en galeries imbriquées ; une saisie suit son enregistrement ; propriété d'une galerie hors de ses lignes : celles des galeries externes seulement), préfixée de l'instance pour un contrôle interne d'un composant, dont les lignes sont aussi celles des galeries qui englobent l'instance (`Enclosing` : `cmpLigne/lblValeur.Text#@2`).

## Dépôt de fichiers

`FilesAsync(cible, fichiers)` (message `files`) : `AddMedia` range le dernier fichier en saisies de `Media` (son URI) et `FileName`, puis joue `OnChange` ; `Attachments` range la liste entière en saisie de `Attachments` (table `Name`, `Value`), puis joue `OnAddFile` si une URI est apparue, `OnUndoRemoveFile` si une pièce enregistrée (d'`Items`) est revenue, `OnRemoveFile` si une a disparu. Ces sorties (`FileOutputs`) ne viennent que de là : sans dépôt, `Media` et `FileName` blank, `Attachments` table vide ; `Reset` les efface comme les autres saisies.

## Listes de choix

Table `Selections` : contrôle → (entrée par défaut, `Pick`, première ligne si défaut absent). `Pick` : `Text` (valeur de la colonne `Value` ou de la première), `Record`, `Table`. `SelectionPropertyAsync` calcule `Selected`, `SelectedItems`, `SelectedText` d'après `Items`, les saisies (`SetProperty` sur `Selected`) puis l'entrée par défaut. Les lignes sont comparées champ à champ (`Same`), colonnes table ignorées. Un choix (`PickAsync`) joue `OnChange` si la sélection a changé ; la `Toolbar`, liste de boutons, joue `OnSelect` à chaque clic.

## Galeries

Une table de données (`DataTable`) et une grille moderne (`ModernDataGrid`) sont des galeries pour le moteur (`Element.IsGallery`) : leurs colonnes sont leur modèle. La grille a une sélection multiple : lignes cochées par `pick` (`_checked`, dans l'ordre des coches ; `Selected` : la dernière, `SelectedItems` : toutes, blank sans coche) et un tri par colonne (`SortAsync`, `_sort`) appliqué dans `LinesAsync`. La galerie de cartes (`ModernCardGallery`) partage cette sélection (`Checks`), sans tri ni recherche : l'UI envoie une carte en choix simple, l'ensemble basculé en multiple. La Table OneGrid (`Table`) aussi, une ligne à la fois ; ses enfants `TableDataField` (gabarit interne absent du catalogue) sont chargés en colonnes de table de données (`AppLoader.TableField` : en-tête `FieldDisplayName`, cellule `Text(ThisItem.<FieldName>)`) ; sans `Items`, aucune ligne publiée (état « non connectée »), comme le `DataGrid`.

État : `_rows` (ligne en cours d'évaluation, 1 = première), `_selected` (ligne choisie : identité, dernière position, compte `_writes` et `_ops` de sa source au dernier relevé ; clé = galerie + lignes des galeries englobantes : `SelectionKeyAsync`).

- `Lines` (`LinesAsync`) : lignes de `Items`, identités et positions, calculées une fois par valeur de `Items` (gardées avec sa cellule).
- **Pagination** : une galerie sur une table de l'app (`Paged` : `Items` cite une table du `.msapr`, collections locales exclues) ne charge que `PageSize` (100) lignes ; `LoadMore` (appelé par `ViewportAsync`) ajoute des paquets de 100 quand la fenêtre approche de la fin des lignes chargées (`PageMargin` = 20). `Items` délégué (`QueryTable`, ou la table elle-même : `SourceTable.All`) : chaque paquet est une page lue dans la source (`LoadAsync`), sans plafond ; sinon (`AddColumns` sur une requête…) les lignes lues, tronquées en mémoire. Lignes chargées par cellule de `Items` (une galerie imbriquée pagine par ligne englobante), atome `p:<galerie>` ([runtime](runtime.md#réactivité)). Relevé dans Studio. Une valeur de `Items` neuve — écriture, `Refresh`, requête changée — recharge une galerie **non triée** : chargement remis à `PageSize` et fenêtre au début (`ResetWindow`, [publication](runtime.md#publication)) — relevé au player publié ; la preview de Studio garde le chargement ([support](../support.md#galeries)). Une galerie **triée** (`Sorted` : `Items` cite un `Sort`/`SortByColumns`) ne se recharge pas : elle garde ses lignes et sa fenêtre.
- `RowId` : identité d'un enregistrement : `clé=valeur` s'il porte la clé primaire d'une table du `.msapr`, sinon `@n`, attribué à l'objet (`ConditionalWeakTable` : un enregistrement recréé, même identique, en reçoit une autre). `RowKeyAsync` : celle de la ligne en cours, pour les clés.
- `Selected` (`SelectedRecord`) : colonnes de la ligne et contrôles du modèle (`ControlRecord` lié à la ligne : `PropertyInRowAsync`) ; `__Row` : colonnes seules ; `__Copy` : `Selected` avec les valeurs des contrôles copiées (`Copy`) ; cibles de la réécriture de `Patch` et `Collect`. Formulaire : `Item` réduit aux colonnes de sa source.
- `RowAsync` : ligne en cours, sinon sélectionnée.
- `SelectedRowAsync` : choisie (`Select`), là où est son enregistrement (`RowId`) tant qu'il est présent ; disparu, le sort dépend des écritures de la source depuis la dernière lecture (`OpsFor(g)` = somme du compteur `_ops` par atome des atomes que citent ses `Items`) — relevés N1 et N10 ([support](../support.md#galeries)) : deux opérations ou plus (le `Remove` accompagné d'une autre écriture) → première ligne ; une seule → table de l'app ou galerie triée : sélection perdue (0), sinon (collection non triée) la ligne à la position ; sans écriture → la position, bornée. Une galerie triée (`Sorted`) perd sa sélection dès une écriture ou un `Refresh`, même si sa ligne reste chargée ; une galerie non triée rechargée avec la sélection au-delà des lignes chargées retombe sur la première ligne. Sinon `Default`, sinon la première ; 0 si vide. Position et comptes relevés à chaque lecture.
- `InRowAsync(galerie, ligne, action)` : évalue dans une ligne.
- `ThisItemAsync(scope, isSelected)` : ligne de la galerie (avec `IsSelected` si la formule s'en sert, pour garder la ligne de la table dans `Patch(T, ThisItem, …)`), ou enregistrement du formulaire.
- `GalleryPropertyAsync` : `Selected`, `AllItems` (lignes chargées d'une galerie paginée), `AllItemsCount`, `TemplateHeight`/`TemplateWidth`, `VisibleIndex` (fenêtre de l'UI : `WindowAsync`, `Runtime.Publish`).
- `SelectAsync(e, ligne?, enfant?)` : `Select(contrôle)` joue son `OnSelect` ; `Select(galerie, ligne, contrôle?)` sélectionne la ligne puis joue l'`OnSelect` du contrôle (ou de la galerie) dans cette ligne ; un contrôle de galerie sélectionne aussi sa ligne.
- Un contrôle lu hors de sa ligne (ailleurs dans l'écran, ou dans une ligne d'une autre galerie) vaut celui de la ligne sélectionnée.
- Propriété de la galerie elle-même : hors de ses lignes (`OutsideRows` : `Items`, `Default`, formule sans `ThisItem`), sinon propre à chaque ligne (`TemplateFill`…).
- Galeries imbriquées : les `Items` de l'intérieure voient le `ThisItem` de l'extérieure ; sélection et saisies propres à chaque ligne extérieure.

## Formulaires

`FormState` par formulaire (`_forms`) : `Mode`, `Record` (soumis), `LastSubmit`, `Error`, `ErrorKind`. `IsForm` : `Form`, `FormViewer`. Carte (`IsCard`) : enfant direct d'un formulaire avec `DataField`.

- Enregistrement affiché (`FormRecordAsync`) : vide en mode New, sinon le dernier soumis, sinon `Item`.
- Mode initial : `FormViewer` : View ; sinon `DefaultMode`, à défaut Edit.
- `FormPropertyAsync` : `Mode`, `DisplayMode` (sans formule : View en mode View, sinon Edit), `Updates`, `Unsaved` (une saisie dans le formulaire), `LastSubmit`, `Error`, `ErrorKind`, `Valid`. `ThisItem` des cartes : `FormRecordAsync`.
- `CardValidAsync` : valide si `CardErrorAsync` est vide (`CardFilledAsync` : requis renseigné ; sinon contrainte de la colonne). `Valid` du formulaire : toutes les cartes.
- `UpdatesAsync` : `DataField` de chaque carte → valeur de son `Update` ; `null` si une carte est en erreur.
- `SubmitAsync` : mode View : sans effet. Formulaire invalide : rien d'écrit, `Error`, `ErrorKind.Validation`, `OnFailure`. Sinon `Patch` (Edit) ou `Collect` (New) dans `DataSource`, puis `OnSuccess` (le formulaire passe en Edit sur l'enregistrement soumis) ou `OnFailure` (`ErrorKind.Sync`, erreur notée pour `Errors`).
- `FormActionAsync` : `NewForm`, `EditForm`, `ViewForm`, `ResetForm` (`ResetFormControls` efface les saisies des cartes), `SubmitForm`.

## Composants

Définition (`Element` de kind `Component`) : un écran dont les propriétés personnalisées sont celles de l'élément. Pile `_instances` : instance en cours.

- `InInstanceAsync(instance, action)` : évalue pour une instance ; dans une formule de la définition, `cmpX` désigne l'instance en cours.
- `ComponentPropertyAsync` : propriété de la définition lue dans une instance, ou propriété d'instance sans formule propre : celle de la définition, évaluée pour l'instance. Entrée : formule de l'instance, sinon `Default` de la définition.
- `CallComponentAsync(composant, fonction, args)` : corps dans la définition (`OutputFunction`, `Action`) ou sur l'instance (`InputFunction`, `Event`, sinon `Default`). Paramètres en portée (locals). Corps de l'instance évalué dans la portée de l'app. Sans corps : `true` (comportement) ou vide.
- `ResetComponentAsync` : efface les saisies préfixées `instance/`, puis `OnReset` de la définition.
- Composants de bibliothèque : définitions chargées avec celles de l'app ([chargement](loading.md)), exécutées ici comme des composants locaux ; bibliothèque introuvable : instance opaque.

## Timers

Horloge virtuelle en ms. Le temps n'avance qu'à la fin d'une étape de test (`AdvanceTimersAsync`, appelée par `TestRunner`) : jusqu'à la prochaine échéance des timers de l'écran courant ; ceux des autres écrans sont en pause. Horloge de l'hôte (`Clock`, temps réel du [runtime de dev](hosting.md)) : `AdvanceTimersAsync` n'atteint que les échéances passées, `NextTimerEnd` donne la prochaine.

- État : `_running` (démarrage, échéance), `_starts` (`Start` à la dernière observation), `_values` (`Value` affichée), `_paused` (temps écoulé d'un timer arrêté).
- `ShowTimersAsync(écran)` : démarre les timers en `AutoStart` ou `Start` vrai.
- Fin d'étape : `Start` passé à vrai : démarrage (`OnTimerStart`) ; à faux : arrêt (la `Value` est figée, le démarrage suivant reprend).
- Échéance (démarrage + `Duration`) : `OnTimerEnd`, redémarrage si `Repeat`.
- `Value` : temps écoulé, relevé à chaque avancée seulement ; `OnTimerStart` voit la valeur précédente.
- `ResetTimer` : arrêt, `Value` à 0.

## Étendre

- Contrôle de saisie : une ligne dans `Inputs`.
- Liste de choix : une ligne dans `Selections`.
- Nouveau contrôle à état propre : méthode `XxxPropertyAsync` dans un nouveau `Runtime.Xxx.cs`, branchée dans `ComputePropertyAsync` ; état remis à zéro dans `ResetControls` ; lu et écrit avec un atome ([runtime](runtime.md#réactivité)).
