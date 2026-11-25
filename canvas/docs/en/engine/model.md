# Model

Representation of a loaded app. No logic: `Loading` produces it, all read it. [Back](../engine.md)

## Files

| File | Types |
|---|---|
| `Model/CanvasApp.cs` | `CanvasApp`, `Element`, `Formula`, `ComponentFunction`, `Parameter`, `AppLayout`, `ScreenRules`, `Media`, `AppData`, `DataSource`, `Tabular`, `Column` |
| `Model/Connector.cs` | `Connector`, `Operation`, `OperationParam`, `WadlType` (`WadlScalar`, `WadlArray`, `WadlObject`, `WadlRef`) |

## Types

**`CanvasApp`**: `Elements` (flat list), `Screens` (Studio order, the first is the start screen when there is no `App.StartScreen`), `Data` (`AppData`), `Enums` (values of the catalog enums), `Layout` (`AppLayout`), `Media` (`Media`).

**`Element`**: App, screen, component definition or control (`ElementKind`).

| Field | Meaning |
|---|---|
| `Name`, `Symbol` | name; `Symbol` = `App` for the App |
| `Control` | catalog type; `CanvasComponent` for a component instance; `null`: unknown type (opaque) |
| `Parent`, `Screen` | direct container; screen (or component definition) containing the element |
| `ItemScope` | gallery or form whose row is in scope (`ThisItem`) |
| `Items` | property providing the rows: `Items` (gallery) or `DataSource` (form) |
| `OuterScope` | nested gallery: scope of its `Items` (enclosing gallery or form) |
| `Props` | readable properties → catalog type |
| `Formulas` | property → `Formula(Text, Behavior, Params?)` |
| `Defaults` | default formulas of the properties without formula (catalog; component instance: `Default` of the inputs) |
| `Functions` | functions of a component (`ComponentFunction`: return, parameters, `Behavior`, `FunctionScope`) |
| `Component` | definition of a component instance |

**Property and column types**: catalog strings (`Text`, `Number`, `Boolean`, `Color`, `DateTime`, `Date`, `Image`, `Enum:<name>`, `Record`, `Table`…), converted into Power Fx types by `Typing/Types`.

**`AppLayout`**: display settings read from `msapp/Properties.json` — `Responsive`, design dimensions `Width`/`Height`, `MaintainAspectRatio`, `ShowStatusBar`, and `Screens` (`ScreenRules`): depending on the app type (`DocumentAppType`), `MinWidth`/`MinHeight` and `SizeBreakpoints`, which the loader stores as defaults of `App.MinScreenWidth/Height` and `App.SizeBreakpoints`, where the catalog's default formulas read them.

**`Media`** (an app media): `Name` (in the formulas, from `References/Resources.json`), `ContentType`, `Content` (bytes; null for a resource without a file, like `SampleImage`), `Uri` (path of a player sample resource, "/ctrllib/…"; the host replaces it, `RunContext.SampleUrl`). The engine produces no URL: the host serves the bytes and gives the name a URL (`Hosting/DevServer`, `RunContext.MediaUrl`).

**`AppData`**: `Sources`, `Connectors`, `OptionSets` (name → labels), `OptionValues` (name → value → label), `BooleanOptionSets` (Yes/No choices), `Themes` (modern themes: `Name`, `Key`, `HueTorsion`, `Vibrancy`, `PrimaryLocked`, `Font`, `Overrides` — shades adjusted by hand: 16 slots aligned on the ramp indices, as `rrggbb`, null for an empty or malformed slot), `RowLimit` (the app's data row limit, 1 to 10,000: rows of a non-delegated read).

**`DataSource`**: `Name`, `LogicalName`, `Columns` (`null`: opaque source: Excel without metadata), `PrimaryKey`, `PrimaryName`, `EntitySet` (Dataverse), `Tabular` (tabular connector).

**`Tabular`**: `Api`, `Dataset`, `Table`, address (`BaseUrl`, `Encode`, `KeyQuery`), `Connection` (the app's reference), delegation capabilities: `Functions` (the source's filter functions), `Filters` (per column), `Sortable`.

**`Column`**: `Name` (in the formulas), `Logical`, `Display` (`Names` = the three), `Type`:

| Type | Details |
|---|---|
| `Text`, `Number`, `Boolean`, `Guid`, `Date`, `DateTime`, `Image`, `File`, `Untyped` | `Unzoned`: date and time without time zone; `Integer`: truncated average |
| `Choice`, `Choices` | `OptionSet` |
| `Lookup`, `Relation` | `Targets` (linked tables), `Navigation` (Web API property), `Referencing` (lookup targeted by a 1-N relationship) |
| `Record`, `Table` | `Fields`: SharePoint choice, person, image, lookup; multiple choices and persons |

Constraints: `Required`, `MaxLength`, `MinValue`, `MaxValue`. Others: `Default` (value of `Defaults`), `ReadOnly` (filled by the source, never written).

**`Connector`**: `Name` (formula namespace), `Api` (`shared_office365users`), `Operations`, `Types` (named types of the WADL). `Operation.Behavior`: method other than GET. `OperationParam.In`: `Path`, `Query`, `Header`, `Body`.

## Extending

- New information on an element: field of `Element`, filled in `AppLoader.Add`.
- New column type: value of `Column.Type`, then see "Column type" in [engine](../engine.md#where-to-change).
