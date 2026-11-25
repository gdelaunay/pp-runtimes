# Modèle

Représentation d'une app chargée. Aucune logique : `Loading` le produit, tous le lisent. [Retour](../engine.md)

## Fichiers

| Fichier | Types |
|---|---|
| `Model/CanvasApp.cs` | `CanvasApp`, `Element`, `Formula`, `ComponentFunction`, `Parameter`, `AppLayout`, `ScreenRules`, `Media`, `AppData`, `DataSource`, `Tabular`, `Column` |
| `Model/Connector.cs` | `Connector`, `Operation`, `OperationParam`, `WadlType` (`WadlScalar`, `WadlArray`, `WadlObject`, `WadlRef`) |

## Types

**`CanvasApp`** : `Elements` (liste plate), `Screens` (ordre de Studio, le premier est l'écran de départ à défaut de `App.StartScreen`), `Data` (`AppData`), `Enums` (valeurs des enums du catalogue), `Layout` (`AppLayout`), `Media` (`Media`).

**`Element`** : App, écran, définition de composant ou contrôle (`ElementKind`).

| Champ | Sens |
|---|---|
| `Name`, `Symbol` | nom ; `Symbol` = `App` pour l'App |
| `Control` | type du catalogue ; `CanvasComponent` pour une instance de composant ; `null` : type inconnu (opaque) |
| `Parent`, `Screen` | contenant direct ; écran (ou définition de composant) qui contient l'élément |
| `ItemScope` | galerie ou formulaire dont la ligne est en portée (`ThisItem`) |
| `Items` | propriété qui fournit les lignes : `Items` (galerie) ou `DataSource` (formulaire) |
| `OuterScope` | galerie imbriquée : portée de ses `Items` (galerie ou formulaire englobant) |
| `Props` | propriétés lisibles → type du catalogue |
| `Formulas` | propriété → `Formula(Text, Behavior, Params?)` |
| `Defaults` | formules par défaut des propriétés sans formule (catalogue ; instance de composant : `Default` des entrées) |
| `Functions` | fonctions d'un composant (`ComponentFunction` : retour, paramètres, `Behavior`, `FunctionScope`) |
| `Component` | définition d'une instance de composant |

**Types de propriété et de colonne** : chaînes du catalogue (`Text`, `Number`, `Boolean`, `Color`, `DateTime`, `Date`, `Image`, `Enum:<nom>`, `Record`, `Table`…), converties en types Power Fx par `Typing/Types`.

**`AppLayout`** : réglages d'affichage lus de `msapp/Properties.json` — `Responsive`, dimensions de conception `Width`/`Height`, `MaintainAspectRatio`, `ShowStatusBar`, et `Screens` (`ScreenRules`) : selon le type d'app (`DocumentAppType`), `MinWidth`/`MinHeight` et `SizeBreakpoints`, que le chargeur range comme défauts d'`App.MinScreenWidth/Height` et `App.SizeBreakpoints`, où les lisent les formules par défaut du catalogue.

**`Media`** (un média de l'app) : `Name` (dans les formules, d'après `References/Resources.json`), `ContentType`, `Content` (octets ; null pour une ressource sans fichier, comme `SampleImage`), `Uri` (chemin d'une ressource d'exemple du player, « /ctrllib/… » ; l'hôte la remplace, `RunContext.SampleUrl`). Le moteur ne produit aucune URL : l'hôte sert les octets et donne une URL au nom (`Hosting/DevServer`, `RunContext.MediaUrl`).

**`AppData`** : `Sources`, `Connectors`, `OptionSets` (nom → libellés), `OptionValues` (nom → valeur → libellé), `BooleanOptionSets` (choix Oui/Non), `Themes` (thèmes modernes : `Name`, `Key`, `HueTorsion`, `Vibrancy`, `PrimaryLocked`, `Font`, `Overrides` — teintes retouchées à la main : 16 cases alignées sur les indices de la rampe, en `rrggbb`, null pour une case vide ou mal formée), `RowLimit` (limite de lignes de données de l'app, 1 à 10 000 : lignes d'une lecture non déléguée).

**`DataSource`** : `Name`, `LogicalName`, `Columns` (`null` : source opaque : Excel sans métadonnées), `PrimaryKey`, `PrimaryName`, `EntitySet` (Dataverse), `Tabular` (connecteur tabulaire).

**`Tabular`** : `Api`, `Dataset`, `Table`, adresse (`BaseUrl`, `Encode`, `KeyQuery`), `Connection` (référence de l'app), capacités de délégation : `Functions` (fonctions de filtre de la source), `Filters` (par colonne), `Sortable`.

**`Column`** : `Name` (dans les formules), `Logical`, `Display` (`Names` = les trois), `Type` :

| Type | Détail |
|---|---|
| `Text`, `Number`, `Boolean`, `Guid`, `Date`, `DateTime`, `Image`, `File`, `Untyped` | `Unzoned` : date-heure sans fuseau ; `Integer` : moyenne tronquée |
| `Choice`, `Choices` | `OptionSet` |
| `Lookup`, `Relation` | `Targets` (tables liées), `Navigation` (propriété de la Web API), `Referencing` (lookup visé par une relation 1-N) |
| `Record`, `Table` | `Fields` : choix, personne, image, recherche de SharePoint ; choix et personnes multiples |

Contraintes : `Required`, `MaxLength`, `MinValue`, `MaxValue`. Autres : `Default` (valeur de `Defaults`), `ReadOnly` (remplie par la source, jamais écrite).

**`Connector`** : `Name` (espace de noms des formules), `Api` (`shared_office365users`), `Operations`, `Types` (types nommés de la WADL). `Operation.Behavior` : méthode autre que GET. `OperationParam.In` : `Path`, `Query`, `Header`, `Body`.

## Étendre

- Nouvelle information sur un élément : champ de `Element`, rempli dans `AppLoader.Add`.
- Nouveau type de colonne : valeur de `Column.Type`, puis voir « Type de colonne » dans [engine](../engine.md#où-toucher-pour).
