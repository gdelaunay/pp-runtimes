# Chargement

Lit un dossier d'app en `CanvasApp` ([modèle](model.md)). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Loading/AppLoader.cs` | `Src/*.pa.yaml` et composants des bibliothèques → éléments ; les quatre formes d'app |
| `Loading/Staging.cs` | octets sans chemin durable (dépôt de la page, `.msapp` extrait d'un `.zip`) → cache par empreinte ([hosting](hosting.md#http-de-lhôte)) |
| `Loading/Catalog.cs` | catalogue des contrôles (`reference/controls.json`, `app-screen.json`, embarqués) |
| `Loading/Msapr.cs` | archive `.msapr` → `AppData`, `AppLayout` et `Media` |
| `Loading/Cdp.cs` | table d'un connecteur tabulaire → `DataSource` |
| `Loading/Wadl.cs` | description WADL → `Connector` |

## Formes d'une app

`AppLoader.Load(chemin, libraries?)` ouvre quatre formes, et `LooksLikeApp(dossier)` dit si un chemin est l'une d'elles — la même règle sert à l'explorateur de la page ([hosting](hosting.md#http-de-lhôte)) : ce qu'il marque ouvrable s'ouvre, rien de plus.

| Forme | Lecture |
|---|---|
| dossier dépaqueté | `Src/*.pa.yaml` + le `*.msapr` à la racine |
| `.msapp` | l'archive elle-même : mêmes entrées que le `.msapr`, sans le préfixe `msapp/`, `Src/*.pa.yaml` compris |
| dossier d'export classique | `manifest.json` + le `.msapp` unique rangé dessous (`Microsoft.PowerApps/apps/<id>/`) ; deux `.msapp` : refus |
| `.zip` d'export | le dossier classique compressé : son `.msapp` unique est extrait dans le cache d'empreinte (`Staging`), puis lu comme archive |

Une app en archive ne porte ni `tests/` ni `libraries/` : les données de test viennent à côté et les bibliothèques par `--libraries`.

## AppLoader

`AppLoader.Load(appDir, libraries = null)` :

1. `Src/` absent : `DirectoryNotFoundException`. YAML invalide : `InvalidDataException` (fichier, ligne).
2. Tous les `*.pa.yaml` de `Src/` (ordre ordinal), en deux passes : `ComponentDefinitions` (toutes les définitions), puis `AddFile` (App, écrans, composants, contrôles).
3. **Bibliothèques de composants** : `ComponentLibraryUniqueName` des instances de l'app, puis de celles des composants des bibliothèques lues → `libraries/<Lib>/Src/Components/*.pa.yaml`, dans `libraries` (`<appDir>/../../libraries` par défaut, structure d'un projet pp-toolkit ; CLI `--libraries`). Leurs définitions sont lues entre les deux passes, avec `unique` : une définition déjà lue (locale, ou d'une bibliothèque précédente) l'emporte ; leurs éléments sont ajoutés après ceux de l'app, `AddFile(root, names)` ne retenant que ces définitions (ni App ni écrans). Bibliothèque introuvable : aucun fichier, ses instances restent opaques, sans erreur.
4. Ordre des écrans : `_EditorState.pa.yaml` → `ScreensOrder`, puis les écrans qu'il ne cite pas.
5. `AppData`, `AppLayout` et `Media` : `Msapr.Find(appDir)` (premier `*.msapr`, archive ouverte une fois pour toutes les lectures), sinon `AppData.Empty`, `AppLayout.Default` et aucun média. L'objet App existe toujours (les formules par défaut des écrans lisent ses propriétés) : un projet sans nœud `App` en reçoit un sans formule. Les défauts d'affichage du type d'app sont alors rangés dans ceux de l'App (`ApplyAppDefaults`).
6. **Défauts des propriétés sans formule** (`Add`) : la règle que Studio a écrite dans `Controls/*.json` du `.msapp` (`Msapr.Rules`), à défaut le défaut du gabarit dans `References/Templates.json` pour le type et la version du contrôle (`Msapr.Templates`, `phoneDefaultValue` retenu sur une app téléphone), à défaut celui du catalogue embarqué. Le pa.yaml n'écrit en effet que ce qui sort du défaut du gabarit : sans les deux premières sources, la propriété prendrait la valeur d'un autre Studio (autres dimensions, autres textes — relevé sur une app exportée en anglais rendue avec les libellés français du catalogue). Un `.msapr` ne porte ni `Controls/*.json` ni leurs règles : un projet dépaqueté garde les défauts du catalogue.

**Contrôle** : type = `Control` sans `@version`. Instance de composant si `CanvasComponent` et `ComponentName` connu (composant local ou d'une bibliothèque chargée) ; type absent du catalogue, définition de composant introuvable : `Control = null`. Entrées = celles du contrôle, de sa variante (`Variant`) et de son conteneur (`GroupContainer` en `AutoLayout` ou `GridLayout`).

**Portées** : un contrôle qui réplique (`Nesting.Replicates`) ouvre une portée `ThisItem` pour ses descendants ; une galerie l'a aussi pour ses propres formules sauf `Items` (portée de l'englobant : `OuterScope`). `Items` est la propriété `Items` ou `DataSource`. Les contrôles à modèle de ligne sans enfant YAML (`ModernAvatarGroup`, `ModernCardGallery`) ouvrent aussi cette portée pour leurs propres formules en `ThisItem.*` (`ItemName`, `Title`…), publiées par ligne comme les contrôles d'un modèle de galerie.

**`Readable`** : propriétés lisibles = entrées + sorties du catalogue, hors type `Behavior` / `Formulas`. `Enum:<nom>` d'après le catalogue. Une formule est d'action si sa propriété est `Behavior` au catalogue ; sur un contrôle hors catalogue, si son nom est en `On…`.

**Formules** : propriété dont la valeur commence par `=`. `Behavior` si le type catalogue est `Behavior` ou si le nom est `On…`. `Defaults` : formules par défaut du catalogue des propriétés sans formule (entrées et sorties — seules celles d'`app-screen.json` en portent sur les sorties : `Screen.Size`, `Screen.Orientation`), plus ceux que le type d'app pose sur l'App.

**Composants** (`ComponentDefinitions`, `DefinitionType: CanvasComponent`, même format dans une bibliothèque) : propriétés de base (`X`, `Y`, `Width`, `Height`, `Visible`, `Fill`) + `CustomProperties` selon `PropertyKind` :

| `PropertyKind` | Propriété lisible | Fonction | Corps |
|---|---|---|---|
| `Input` | oui | non | instance (`Default` à défaut) |
| `Output` | oui | non | définition |
| `OutputFunction` | non | `All` | définition |
| `Action` | non | `Instance`, comportement | définition |
| `InputFunction` | non | `Definition` | instance |
| `Event` | non | `Definition`, comportement | instance |

`DataType` → type catalogue : `Text`, `Number`, `Currency`→`Number`, `Boolean`, `DateAndTime`→`DateTime`, `Color`, `Image` ; autre : `Untyped`.

## Catalog

Contenu, origine et mise à jour du catalogue : [reference](reference.md). `Catalog.Instance` (singleton) : `Controls` (par nom, insensible à la casse), `App`, `Screen`, `Enums()` (valeurs de chaque enum, unies). `ControlDef` : `Inputs`, `Outputs`, `VariantInputs`, `AutoLayoutInputs`, `GridLayoutInputs`, `Nesting`. `PropertyDef` : `Type`, `Default`, `Enum`, `Values`, `Params`.

## Msapr

`Msapr.Data()` lit, dans l'archive (entrée dont le chemin se termine par le suffixe) :

| Entrée | Contenu | Produit |
|---|---|---|
| `References/ModernThemes.json` | thèmes modernes : nom, clé de la rampe (`BasePaletteColor`), torsion, dynamisme, verrou de la couleur principale, police, teintes retouchées (`ColorOverrides`, 16 cases) | `AppData.Themes` (`ModernTheme`) |
| `Properties.json` → `LocalConnectionReferences` | connexion par source | `Tabular.Connection` |
| `Properties.json` → `DefaultConnectedDataSourceMaxGetRowsCount` | limite de lignes de données de l'app (absente : 500) | `AppData.RowLimit` |
| `Properties.json` → `DocumentLayout*`, `ShowStatusBar`, `DocumentAppType` | réglages d'affichage | `AppLayout` (`Layout()`) |
| `References/Resources.json` → images, et leurs fichiers | médias de l'app | `Media` (`Media()`) |
| `References/DataSources.json` | sources, selon `Type` | voir ci-dessous |
| `Controls/*.json` (`.msapp` seul) | règles écrites par Studio, contrôle par contrôle, y compris celles que le pa.yaml omet | `Rules()` → défauts des propriétés sans formule |
| `References/Templates.json` | gabarits utilisés par l'app, nom et version, avec `defaultValue` (et `phoneDefaultValue`) par propriété, sur `property` comme sur `includeProperty` | `Templates()` → défauts des propriétés sans formule |
| `Resources/PublishInfo.json`, `Properties.json` → `Name` | nom d'affichage de l'app (le second est encodé en base64 dans l'archive) | `AppLayout.Name` |

Selon `Type` : `OptionSetInfo` → `OptionSets`, `OptionValues`, `BooleanOptionSets` (indexés par `Table|colonne`) ; `ViewInfo` ignoré ; `ServiceInfo` avec `WadlXml` → `Wadl.Read` ; `ConnectedDataSourceInfo` → `Cdp.Read` ; `NativeCDSDataSourceInfo` → table Dataverse ; `StaticDataSourceInfo` → table d'exemple créée par Studio (colonnes de son mini-schéma `*[Nom:s, …]`, lignes du JSON de `Data`, rangées dans `AppData.Sample` — les données de test les premieres) ; sans métadonnées → source opaque.

`Msapr.Layout()` : `DocumentLayoutScaleToFit` (à false = Réactif), `DocumentLayoutWidth/Height` (dimensions de conception), `DocumentLayoutMaintainAspectRatio`, `ShowStatusBar` et `DocumentAppType` (type d'app : « Phone » ou « DesktopOrTablet » dans les exports vus, « Web » accepté par Studio mais non créable par le portail). Le type d'app pose les minima d'écran et les seuils de taille que Studio écrit dans les règles de l'App (`ScreenRules.ByAppType`, relevés des contrôles publiés : téléphone 640 et `[1200, 1800, 2400]`, tablette ou web 320 et `[600, 900, 1200]` ; valeurs confirmées sur des apps neuves — téléphone au player, tablette en preview — et le web sur une app tablette passée en `Web`, au player) — `AppLoader.ApplyAppDefaults` en fait les défauts de l'App. Une clé absente vaut le défaut d'une app neuve (`AppLayout.Default` : Fixe, 640 × 1136, téléphone). `DocumentLayoutOrientation` et `DocumentLayoutLockOrientation` ne sont pas lus : Studio permute `Width` et `Height` selon l'orientation, et le verrouillage regarde l'appareil, pas le rendu.

`Msapr.Media()` : les entrées de `References/Resources.json` à `Content` « Image ». `Name` est le nom dans les formules ; `ResourceKind` « LocalFile » : octets du fichier à `Path` (relatif au dossier `msapp`, séparateurs `\`) ; « Uri » (`SampleImage`, l'image d'exemple du contrôle Image, présente dans les exports qui en ont un, et `SampleCardImage`, `SampleCardHeaderImage` des cartes modernes) : sans octets, avec son chemin chez le player (`Uri`, « /ctrllib/image/images/SampleImage.svg ») ; fichier absent de l'archive : nom seul. Type de contenu d'après l'extension de `Path` (png, jpg/jpeg, gif, bmp, webp, svg, ico ; sinon `application/octet-stream`). Format relevé d'un export Studio avec images ajoutées : `Name` = nom du fichier d'origine sans extension (espaces et accents gardés ; une formule le cite entre apostrophes, `'Mon Logo été'` ; un nom déjà pris par un contrôle est renommé à l'ajout, `Image1.png` → `Image1_1`), fichier renommé en GUID (`Path` = `Assets\Images\<guid>.png`, dans `msapp/Assets/Images/`), `RootPath` en URL blob signée, non lue. Le moteur ne produit aucune URL : l'hôte sert les octets et donne une URL au nom (`Hosting/DevServer`, `RunContext.MediaUrl`).

**Table Dataverse** (`TableDefinition.EntityMetadata`) : colonnes d'après `Attributes`, noms d'affichage de `NativeCDSDataSourceInfoNameMapping`. Écartées : `IsValidForRead` faux, colonnes techniques (`AttributeOf`, sauf image).

| `AttributeType` | `Column.Type` |
|---|---|
| `String`, `Memo`, `EntityName` | `Text` |
| `Integer`, `BigInt`, `Decimal`, `Double`, `Money` | `Number` |
| `Boolean` | `Boolean` |
| `DateTime` | `Date` (`Format = DateOnly`) ou `DateTime` |
| `Uniqueidentifier` | `Guid` |
| `Lookup`, `Customer`, `Owner` | `Lookup` |
| `Picklist`, `State`, `Status` | `Choice` |
| multi-sélection / image / fichier (`AttributeTypeName`) | `Choices` / `Image` / `File` |

Lookup : nom de la propriété de navigation (`ManyToOneRelationships`) quand elle a un nom d'affichage. Choix sans `OptionSetInfo` : `Untyped`. `Required` : `ApplicationRequired` ou `SystemRequired` si `IsValidForCreate`. Relations 1-N (`OneToManyRelationships`) : colonnes `Relation`. Relations N-N (`ManyToManyRelationships`) : colonnes `ManyToMany`, posées **des deux côtés** quand les deux tables sont dans l'app (un rapport vers une table hors de l'app n'est pas navigable, ignoré) — voir ci-dessous.

**Relations N-N** : le rapport est déclaré dans `ManyToManyRelationships` de l'une ou l'autre table (`SchemaName`, `IntersectEntityName`, les deux `Entity…LogicalName`, `Entity…IntersectAttribute` et `Entity…NavigationPropertyName`). Il est retenu quand les deux tables sont dans l'app ; on pose alors une colonne `ManyToMany` de chaque côté : `Name` = la propriété de navigation de ce côté, `Targets` = `[LogicalName]` de l'autre table, `NtoN` = (`IntersectEntityName` — clé canonique du rapport, identique des deux côtés —, `ThisIsEntity1`, et la navigation de l'autre côté). Le nom d'affichage vient de `NativeCDSDataSourceInfoNameMapping` de ce côté, à défaut du nom de la table de l'autre côté (ce que Studio affiche). `Referencing` reste propre au lookup 1-N, non détourné.

## Cdp

Table d'un connecteur tabulaire (`ConnectedDataSourceInfo`) : schéma JSON de `DataEntityMetadataJson`, noms d'affichage (`ConnectedDataSourceInfoNameMapping`), clé (`x-ms-keyType: primary`, ou `PkColumnName` d'Excel, requise si non générée), capacités (`x-ms-capabilities` : `filterFunctionSupport`, `filterRestrictions`, `sortRestrictions`, `filterFunctions` par colonne), adresse (`CdpRevision.BaseUrl`, `EncodeDataset`).

Types : `string` + `date-time` / `date-no-tz` → `DateTime` (`Unzoned` pour `date-no-tz`), `date` → `Date`, `string` → `Text`, `number` / `integer` → `Number`, `boolean`, objet → `Record`, tableau d'objets → `Table`. Colonnes `x-ms-visibility: internal` et `@…` ignorées ; `x-ms-permission: read-only` → `ReadOnly`.

## Wadl

`Wadl.Read` : `grammars/jsonTypes` → `Types` ; `resources` → `Operation` (méthode, chemin, paramètres, réponse). Paramètres `fixed` de `template/modifyParams` (ex. `connectionId`) masqués. Opération à corps non JSON : ignorée. Réponse : `image`, type nommé (`element`) ou `untypedObject`. Style → `ParamLocation` : `template` → `Path`, `header`, `plain` → `Body`, autre → `Query`.

## Étendre

- Nouvelle propriété de contrôle : `reference/controls.json`, rien dans le code.
- Nouveau type de source dans le `.msapr` : branche de `Msapr.Data`.
- Nouveau type d'attribut Dataverse : `Msapr.ColumnType`.
- Nouveau type de colonne d'un connecteur tabulaire : `Cdp.Column`.
