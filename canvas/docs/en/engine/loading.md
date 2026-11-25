# Loading

Reads an app folder into a `CanvasApp` ([model](model.md)). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Loading/AppLoader.cs` | `Src/*.pa.yaml` and library components → elements; the four app shapes |
| `Loading/Staging.cs` | bytes without a durable path (page drop, `.msapp` extracted from a `.zip`) → cache by hash ([hosting](hosting.md#host-http)) |
| `Loading/Catalog.cs` | control catalog (`reference/controls.json`, `app-screen.json`, embedded) |
| `Loading/Msapr.cs` | `.msapr` archive → `AppData`, `AppLayout` and `Media` |
| `Loading/Cdp.cs` | tabular connector table → `DataSource` |
| `Loading/Wadl.cs` | WADL description → `Connector` |

## App shapes

`AppLoader.Load(path, libraries?)` opens four shapes, and `LooksLikeApp(folder)` says whether a path is one of them — the same rule serves the page's browser ([hosting](hosting.md#host-http)): what it marks as openable opens, nothing more.

| Shape | Reading |
|---|---|
| unpacked folder | `Src/*.pa.yaml` + the `*.msapr` at the root |
| `.msapp` | the archive itself: same entries as the `.msapr`, without the `msapp/` prefix, `Src/*.pa.yaml` included |
| classic export folder | `manifest.json` + the single `.msapp` stored below (`Microsoft.PowerApps/apps/<id>/`); two `.msapp`: refused |
| export `.zip` | the compressed classic folder: its single `.msapp` is extracted into the hash cache (`Staging`), then read as an archive |

An archived app carries neither `tests/` nor `libraries/`: the test data comes alongside and the libraries through `--libraries`.

## AppLoader

`AppLoader.Load(appDir, libraries = null)`:

1. `Src/` absent: `DirectoryNotFoundException`. Invalid YAML: `InvalidDataException` (file, line).
2. All `*.pa.yaml` of `Src/` (ordinal order), in two passes: `ComponentDefinitions` (all definitions), then `AddFile` (App, screens, components, controls).
3. **Component libraries**: `ComponentLibraryUniqueName` of the app's instances, then of those of the components of the libraries read → `libraries/<Lib>/Src/Components/*.pa.yaml`, in `libraries` (`<appDir>/../../libraries` by default, layout of a pp-toolkit project; CLI `--libraries`). Their definitions are read between the two passes, with `unique`: a definition already read (local, or from a previous library) wins; their elements are added after the app's, `AddFile(root, names)` keeping only these definitions (neither App nor screens). Library not found: no file, its instances stay opaque, without error.
4. Screen order: `_EditorState.pa.yaml` → `ScreensOrder`, then the screens it does not mention.
5. `AppData`, `AppLayout` and `Media`: `Msapr.Find(appDir)` (first `*.msapr`, archive opened once for all reads), otherwise `AppData.Empty`, `AppLayout.Default` and no media. The App object always exists (the screens' default formulas read its properties): a project without an `App` node gets one without formula. The display defaults of the app type are then stored in the App's (`ApplyAppDefaults`).
6. **Defaults of properties without formula** (`Add`): the rule Studio wrote in the `.msapp`'s `Controls/*.json` (`Msapr.Rules`), otherwise the template default in `References/Templates.json` for the control's type and version (`Msapr.Templates`, `phoneDefaultValue` kept on a phone app), otherwise the embedded catalog's. The pa.yaml indeed only writes what departs from the template default: without the first two sources, the property would take another Studio's value (other dimensions, other texts — observed on an app exported in English rendered with the catalog's French labels). A `.msapr` carries neither `Controls/*.json` nor their rules: an unpacked project keeps the catalog defaults.

**Control**: type = `Control` without `@version`. Component instance if `CanvasComponent` and `ComponentName` known (local component or from a loaded library); type absent from the catalog, component definition not found: `Control = null`. Inputs = those of the control, of its variant (`Variant`) and of its container (`GroupContainer` in `AutoLayout` or `GridLayout`).

**Scopes**: a replicating control (`Nesting.Replicates`) opens a `ThisItem` scope for its descendants; a gallery also has it for its own formulas except `Items` (scope of the enclosing one: `OuterScope`). `Items` is the `Items` or `DataSource` property. Row-template controls without YAML children (`ModernAvatarGroup`, `ModernCardGallery`) also open this scope for their own `ThisItem.*` formulas (`ItemName`, `Title`…), published per row like a gallery's template controls.

**`Readable`**: readable properties = catalog inputs + outputs, excluding the `Behavior` / `Formulas` types. `Enum:<name>` from the catalog. A formula is a behavior formula if its property is `Behavior` in the catalog; on a control outside the catalog, if its name starts with `On…`.

**Formulas**: property whose value starts with `=`. `Behavior` if the catalog type is `Behavior` or if the name is `On…`. `Defaults`: the catalog's default formulas of the properties without formula (inputs and outputs — only those of `app-screen.json` carry some on outputs: `Screen.Size`, `Screen.Orientation`), plus those the app type sets on the App.

**Components** (`ComponentDefinitions`, `DefinitionType: CanvasComponent`, same format in a library): base properties (`X`, `Y`, `Width`, `Height`, `Visible`, `Fill`) + `CustomProperties` according to `PropertyKind`:

| `PropertyKind` | Readable property | Function | Body |
|---|---|---|---|
| `Input` | yes | no | instance (`Default` otherwise) |
| `Output` | yes | no | definition |
| `OutputFunction` | no | `All` | definition |
| `Action` | no | `Instance`, behavior | definition |
| `InputFunction` | no | `Definition` | instance |
| `Event` | no | `Definition`, behavior | instance |

`DataType` → catalog type: `Text`, `Number`, `Currency`→`Number`, `Boolean`, `DateAndTime`→`DateTime`, `Color`, `Image`; other: `Untyped`.

## Catalog

Content, origin and update of the catalog: [reference](reference.md). `Catalog.Instance` (singleton): `Controls` (by name, case-insensitive), `App`, `Screen`, `Enums()` (values of each enum, merged). `ControlDef`: `Inputs`, `Outputs`, `VariantInputs`, `AutoLayoutInputs`, `GridLayoutInputs`, `Nesting`. `PropertyDef`: `Type`, `Default`, `Enum`, `Values`, `Params`.

## Msapr

`Msapr.Data()` reads, in the archive (entry whose path ends with the suffix):

| Entry | Content | Produces |
|---|---|---|
| `References/ModernThemes.json` | modern themes: name, ramp key (`BasePaletteColor`), torsion, vibrancy, primary color lock, font, adjusted shades (`ColorOverrides`, 16 slots) | `AppData.Themes` (`ModernTheme`) |
| `Properties.json` → `LocalConnectionReferences` | connection per source | `Tabular.Connection` |
| `Properties.json` → `DefaultConnectedDataSourceMaxGetRowsCount` | the app's data row limit (missing: 500) | `AppData.RowLimit` |
| `Properties.json` → `DocumentLayout*`, `ShowStatusBar`, `DocumentAppType` | display settings | `AppLayout` (`Layout()`) |
| `References/Resources.json` → images, and their files | app media | `Media` (`Media()`) |
| `References/DataSources.json` | sources, according to `Type` | see below |
| `Controls/*.json` (`.msapp` only) | rules written by Studio, control by control, including those the pa.yaml omits | `Rules()` → defaults of properties without formula |
| `References/Templates.json` | templates used by the app, name and version, with `defaultValue` (and `phoneDefaultValue`) per property, on `property` as on `includeProperty` | `Templates()` → defaults of properties without formula |
| `Resources/PublishInfo.json`, `Properties.json` → `Name` | the app's display name (the second is base64-encoded in the archive) | `AppLayout.Name` |

According to `Type`: `OptionSetInfo` → `OptionSets`, `OptionValues`, `BooleanOptionSets` (indexed by `Table|column`); `ViewInfo` ignored; `ServiceInfo` with `WadlXml` → `Wadl.Read`; `ConnectedDataSourceInfo` → `Cdp.Read`; `NativeCDSDataSourceInfo` → Dataverse table; `StaticDataSourceInfo` → sample table created by Studio (columns of its mini-schema `*[Name:s, …]`, rows of the `Data` JSON, stored in `AppData.Sample` — the test data first); without metadata → opaque source.

`Msapr.Layout()`: `DocumentLayoutScaleToFit` (false = Responsive), `DocumentLayoutWidth/Height` (design dimensions), `DocumentLayoutMaintainAspectRatio`, `ShowStatusBar` and `DocumentAppType` (app type: "Phone" or "DesktopOrTablet" in the exports seen, "Web" accepted by Studio but not creatable from the portal). The app type sets the screen minimums and size breakpoints that Studio writes in the App's rules (`ScreenRules.ByAppType`, observed from the published controls: phone 640 and `[1200, 1800, 2400]`, tablet or web 320 and `[600, 900, 1200]`; values confirmed on new apps — phone on the player, tablet in preview — and web on a tablet app switched to `Web`, on the player) — `AppLoader.ApplyAppDefaults` makes them the App's defaults. A missing key is the default of a new app (`AppLayout.Default`: Fixed, 640 × 1136, phone). `DocumentLayoutOrientation` and `DocumentLayoutLockOrientation` are not read: Studio swaps `Width` and `Height` according to the orientation, and the lock concerns the device, not the rendering.

`Msapr.Media()`: the entries of `References/Resources.json` with `Content` "Image". `Name` is the name in the formulas; `ResourceKind` "LocalFile": bytes of the file at `Path` (relative to the `msapp` folder, `\` separators); "Uri" (`SampleImage`, the Image control's sample image, present in the exports that have one, and `SampleCardImage`, `SampleCardHeaderImage` of the modern cards): without bytes, with its path on the player (`Uri`, "/ctrllib/image/images/SampleImage.svg"); file absent from the archive: name only. Content type from the extension of `Path` (png, jpg/jpeg, gif, bmp, webp, svg, ico; otherwise `application/octet-stream`). Format observed from a Studio export with added images: `Name` = original file name without extension (spaces and accents kept; a formula quotes it in apostrophes, `'Mon Logo été'`; a name already taken by a control is renamed when added, `Image1.png` → `Image1_1`), file renamed as a GUID (`Path` = `Assets\Images\<guid>.png`, in `msapp/Assets/Images/`), `RootPath` as a signed blob URL, not read. The engine produces no URL: the host serves the bytes and gives the name a URL (`Hosting/DevServer`, `RunContext.MediaUrl`).

**Dataverse table** (`TableDefinition.EntityMetadata`): columns from `Attributes`, display names from `NativeCDSDataSourceInfoNameMapping`. Left out: `IsValidForRead` false, technical columns (`AttributeOf`, except image).

| `AttributeType` | `Column.Type` |
|---|---|
| `String`, `Memo`, `EntityName` | `Text` |
| `Integer`, `BigInt`, `Decimal`, `Double`, `Money` | `Number` |
| `Boolean` | `Boolean` |
| `DateTime` | `Date` (`Format = DateOnly`) or `DateTime` |
| `Uniqueidentifier` | `Guid` |
| `Lookup`, `Customer`, `Owner` | `Lookup` |
| `Picklist`, `State`, `Status` | `Choice` |
| multi-select / image / file (`AttributeTypeName`) | `Choices` / `Image` / `File` |

Lookup: name of the navigation property (`ManyToOneRelationships`) when it has a display name. Choice without `OptionSetInfo`: `Untyped`. `Required`: `ApplicationRequired` or `SystemRequired` if `IsValidForCreate`. 1-N relationships (`OneToManyRelationships`): `Relation` columns. N-N relationships (`ManyToManyRelationships`): `ManyToMany` columns, set **on both sides** when both tables are in the app (a link to a table outside the app is not navigable, ignored) — see below.

**N-N relationships**: the link is declared in the `ManyToManyRelationships` of either table (`SchemaName`, `IntersectEntityName`, the two `Entity…LogicalName`, `Entity…IntersectAttribute` and `Entity…NavigationPropertyName`). It is kept when both tables are in the app; a `ManyToMany` column is then set on each side: `Name` = the navigation property on that side, `Targets` = `[LogicalName]` of the other table, `NtoN` = (`IntersectEntityName` — canonical key of the link, identical on both sides —, `ThisIsEntity1`, and the navigation on the other side). The display name comes from `NativeCDSDataSourceInfoNameMapping` on that side, otherwise from the name of the table on the other side (what Studio displays). `Referencing` stays specific to the 1-N lookup, not diverted.

## Cdp

Tabular connector table (`ConnectedDataSourceInfo`): JSON schema of `DataEntityMetadataJson`, display names (`ConnectedDataSourceInfoNameMapping`), key (`x-ms-keyType: primary`, or Excel's `PkColumnName`, required if not generated), capabilities (`x-ms-capabilities`: `filterFunctionSupport`, `filterRestrictions`, `sortRestrictions`, `filterFunctions` per column), address (`CdpRevision.BaseUrl`, `EncodeDataset`).

Types: `string` + `date-time` / `date-no-tz` → `DateTime` (`Unzoned` for `date-no-tz`), `date` → `Date`, `string` → `Text`, `number` / `integer` → `Number`, `boolean`, object → `Record`, array of objects → `Table`. Columns `x-ms-visibility: internal` and `@…` ignored; `x-ms-permission: read-only` → `ReadOnly`.

## Wadl

`Wadl.Read`: `grammars/jsonTypes` → `Types`; `resources` → `Operation` (method, path, parameters, response). `fixed` parameters of `template/modifyParams` (e.g. `connectionId`) hidden. Operation with a non-JSON body: ignored. Response: `image`, named type (`element`) or `untypedObject`. Style → `ParamLocation`: `template` → `Path`, `header`, `plain` → `Body`, other → `Query`.

## Extending

- New control property: `reference/controls.json`, nothing in the code.
- New source type in the `.msapr`: branch of `Msapr.Data`.
- New Dataverse attribute type: `Msapr.ColumnType`.
- New tabular connector column type: `Cdp.Column`.
