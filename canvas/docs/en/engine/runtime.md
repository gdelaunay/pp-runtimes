# Runtime (core)

Evaluates an app's formulas on `RecalcEngine`, carries the state of a run, keeps the property values in cache with their dependencies, runs the canvas functions. `Runtime` is a `partial` class: the core is here, the rest in [controls](controls.md), [tables](tables.md), [delegation](delegation.md), [connectors](connectors.md). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Execution/Runtime.cs` | state, evaluation, `InvokeAsync` (canvas functions with side effects) |
| `Execution/Runtime.Recalc.cs` | reactivity: cells, dependencies, invalidation, verification |
| `Execution/Runtime.Publish.cs` | listening UI: batch published after each action |
| `Execution/Runtime.Events.cs` | UI events: input, `OnChange`, click, `resize` |
| `Execution/Runtime.Layout.cs` | app dimensions: layout of the `.msapr`, size reported by the host in Responsive (the screen follows them through its default formulas); rendered heights of the controls with `AutoHeight` (`MeasureAsync`) |
| `Execution/Lines.cs` | rows of a gallery: identities and positions |
| `Execution/Runtime.Functions.cs` | `InvokeMoreAsync`: other canvas functions |
| `Execution/ControlRecord.cs` | value of a control in the formulas |
| `Execution/FormulaRewriter.cs` | rewrites before execution |

Property dispatch (`PropertyAsync`, `ComputePropertyAsync`) and cell keys (`KeyAsync`) are in `Execution/Runtime.Controls.cs` ([controls](controls.md)).

## Execution model

- `RecalcEngine` **without its recalculation** (no `SetFormula`: it only knows top-level names, without gallery row, component instance or control state): it only exposes the implemented functions. The dependencies are tracked by the runtime ([reactivity](#reactivity)).
- Each control, screen and the App is a `ControlRecord` (`RecordValue`): `TryGetField` calls `Runtime.PropertyAsync`.
- Types: those of `AppTypes` ([typing](typing.md)), which also adds the execution functions to the config (`CanvasLibrary.AddRuntimeFunctions`); frozen after construction, they can serve several `Runtime`s (`new Runtime(types, context)`). `Runtime` adds the `Delegation` IR transformation.
- `Runtime` implements `ICanvasHost`, `IConnectorHost`, `ITracer`.

## RunContext

Settings of a run, provided by [testing](testing.md) or `Program`:

| Field | Meaning |
|---|---|
| `Data` | test rows per table (`ITableStore` format) |
| `User` | fields of `User()` (`FullName`, `Email`, `Image`, `EntraObjectId`) |
| `Params` | values of `Param(name)` |
| `Store` | `Func<DataSource, ITableStore?>`: row source; absent, or `null` for a table: `MemoryStore` on `Data` |
| `Connectors` | `IConnectorService`; absent: `SimulatedConnectors.Empty` (every call is an error) |
| `MediaUrl` | URL of an app media for the UI (an `Image` value naming a media that has bytes; without bytes, blank); absent: the name stays the name |

## State

Reset by `Reset()` (for each test case): cached values, `_globalValues` (variables, collections, tables), `_contextValues` (per screen), `_overrides` (typed values), navigation history, `CurrentScreen`, `Traces`, `Notifications`, `Launches`, `AssertFailures`, `SaveData` storage, source errors, control state (`ResetControls`). Empty variables and collections, tables reloaded from their source, clock at 0.

`StartAsync()`: `App.OnStart`, start screen (`App.StartScreen`, otherwise the first), `OnVisible`. Returns the error text.

## Evaluation

`EvalAsync(owner, text, behavior, expected, locals?, rowScope = true)`:

1. Depth > `MaxDepth` (64): error.
2. `locals`: otherwise, if the formula reads `ThisItem`, that of the gallery / form of `owner` (`ItemScope`, or `OuterScope` if `rowScope` is false).
3. Compilation cached, key = screen, element, behavior, expected type, locals type, text (`Compile`): `FormulaRewriter.Rewrite` → `CheckResult` (errors in the session language, `I18n.ErrorCulture`) → evaluator, and atoms read ([reactivity](#reactivity)). Invalid formula: error `invalid formula: …`.
4. `RuntimeConfig`: composed values (locals, screen context, globals); services `ICanvasHost`, `IConnectorHost`, `ITracer`.
5. Named formulas read by the formula: recalculated before, if they were invalidated.
6. Unhandled failed write in a top-level action: notification (`_notices`, first error only).
7. End of a top-level evaluation (an action): `SettleAsync` ([reactivity](#reactivity)).

A constant text literal where a closed enumeration is expected: an empty label yields blank, a label naming an option yields that option — not an error (catalog text defaults observed in Studio: `""` of `BorderStyle`/`FontWeight`, `"no"`/`"yes"`/`"Reflow"` of `PowerAppsOneGrid`; `Enum:Font` is text, see [typing](typing.md)). Those of the `BarcodeReader` code component, in lower case or in words (`"solid"`, `"Select to scan"`) and as a CSS weight (`"600"`), give the option of the same name ignoring case and spaces, the weight by its value (300 Lighter, 400 Normal, 600 Semibold, 700 Bold).

`owner = null`: script, on the current screen.

## Control properties

`PropertyAsync(e, property, type)`: a cell ([reactivity](#reactivity)), computed by `ComputePropertyAsync`, first case that applies:

1. component property (`ComponentPropertyAsync`)
2. timer (`TimerProperty`)
3. `App.ActiveScreen`, `Screen.Name`
4. gallery (`GalleryPropertyAsync`), form (`FormPropertyAsync`), `Valid` of a card
5. choice list (`Selected`, `SelectedItems`, `SelectedText`)
6. typed value (`_overrides`, key by `KeyAsync`)
7. formula of the property (excluding behavior)
8. output of an input control → formula of the input that initializes it (`Inputs`)
9. blank

The result goes through `Coerce`: simple value → text, record and table brought back to the type's columns (`Conform`: name, otherwise display name; absent fields blank). A value of an `Image` property naming an app media is then replaced by the URL the host gives it (`RunContext.MediaUrl`), or by blank if the media has no file: the engine builds no URL.

## Reactivity

`Runtime.Recalc.cs`. Each property read is a **cell**: its value is kept with what it read; a write invalidates the cells depending on it, step by step, and they are recalculated at their next read.

- **Key of a cell**: that of an input (`KeyAsync`: `lblNom.Text#@2`, `cmpA/lblValeur.Text`, `cmpLigne/lblValeur.Text#@2` for an instance in a gallery row; gallery row = identity of its record, which keeps its name when its position changes), that is its evaluation context. A cell is only computed with the rows of the galleries enclosing it (`ScopedRows`): a control of another gallery is there the one of its selected row. Formula evaluated without conversion (`Items`, `Item`, `Default`, `DefaultMode`): `FormulaCellAsync`, key prefixed with `=`.
- **Atoms** (what a cell can read, `Track` on read, `Invalidate` on write):

| Atom | Read by | Written by |
|---|---|---|
| key of a cell | `PropertyAsync`, `FormulaCellAsync` | invalidation of what it read |
| `v:<name>` | formula citing the variable, collection, table, named formula (recorded at compilation, user function bodies included); lookups and relationships (`CurrentRows`) | `__Set`, writes of `Collection` and `SourceTable` (`Refresh` included), recalculated named formula |
| `c:<screen>.<name>` | formula citing the context variable | `UpdateContext`, `Navigate` |
| `i:<key>`, `i:<control>` | typed value; `Unsaved` of a form | `SetProperty`, `Reset` |
| `s:<gallery>` | selected row | `Select`, `Reset` |
| `w:<rows key>` | `VisibleIndex` | `ViewportAsync`, reloading of a paged gallery (`ResetWindow`) |
| `p:<gallery>` | loaded rows of a paged gallery | `LoadMore` (window nearing the end, `ViewportAsync`); reloading (new value of `Items`) |
| `f:<form>` | mode, record, error | `SubmitForm`, `NewForm`… |
| `t:<timer>` | `Value` | timer advance, `Reset` |
| `e:<table>` | `Errors` | failed or successful write, `Revert` |
| `screen` | `App.ActiveScreen`, App formulas | `Navigate`, `Back` |
| `h:<Height key>` | `Height` of a control with `AutoHeight` true | `MeasureAsync` (rendered height reported by the host) |
| `layout` | app dimensions (`Runtime.Layout`), on which the screen's depend through its default formulas | `ResizeAsync` (size reported by the host, in Responsive) |

- **Constant defaults**: a catalog default citing neither `Self`, `Parent`, `ThisItem`, element, variable or global object, nor volatile function (`Now`, `Rand`, `User`…) is worth the same everywhere (`4`, `RGBA(0, 0, 0, 0)`, `Align.Left`). Computed once per type and text (`ConstantAsync`), shared by all cells (simple values only). The catalog defaults make up most of a screen's evaluations.
- **Named formulas**: `v:<name>` cells, whose value is stored in the variable the engine reads; recalculated before any formula citing them, if they are invalidated.
- **Variable** (`Set`, `UpdateContext`): a table there is a copy carrying the variable's atom (`Stored`).
- A value depends only on its reads: `Now()`, `Rand()` and connector calls are recalculated when a read changes, like in Power Apps.

**End of an action** (`SettleAsync`): after a top-level evaluation, `StartAsync` and `AdvanceTimersAsync`.

- `Verify`: each cached cell is recalculated without cache in its context and compared; the incremental publication is compared with that of the whole screen (published even without UI). A difference (forgotten dependency) goes into `Inconsistencies`.
- `Evaluations`: number of formulas evaluated (cost of an action).

## Publication

`Runtime.Publish.cs`. `OnUpdate(Publication)`: the listening UI receives one batch per action, nothing if nothing changed. Wire format: [protocol](../protocol.md).

- `Screen`: new screen (or UI plugged in meanwhile), the batch then carries the whole screen; `Rows`: identities of the rows of each gallery and each list in `Items` order (key: gallery and enclosing rows, `galSous#@1`; list: like its properties, without property); `Selected`: identities of the selected rows (`SelectedIdsAsync`; list: `Items` rows with the same value); `Props`: values, by cell key.
- Published properties: those that render, of the App and of the current screen; not the records and tables (`Items`, `Selected`, `AllItems` of a gallery, `Item` of a form), except `Items` of a list (its selection: `Selected`). Gallery controls row by row; properties of a gallery outside its rows (`OutsideRows`: `Items`, `Default`, formula without `ThisItem`) or per row; component controls per instance.
- Each published value (`Spot`) keeps its cell and its context (enclosing rows by identity, instances): after an action, only those whose cell was invalidated are reread (without cell: always), not the whole screen. Rows first: a vanished row takes its values with it, a row entering the window is walked. Value sent if its textual form (`Canonical`) changes.
- Gallery control (including of a component in a row): property without app formula, with a constant default or without default (`IsFixed`): published once, without row, never reread; property whose formula reads neither `ThisItem`, nor `Parent`, nor a control of the same rows, nor a volatile function, nor the component (`RowIndependent`, `Self.X` if `X` is too): one cell for the template (`≡lblNom.Color`), published without row. Only the outputs of input controls can be typed into (`InputAsync`): these values cannot be replaced by an input.
- Gallery window (`ViewportAsync(key, start, count)`, `DefaultWindow` = 50 rows): the identities of the loaded rows are published, the values of the window's rows only. Gallery on a table: the window nearing the end loads one more batch; a write, a `Refresh` or a changed query reload an unsorted gallery — loading at 100 and window at the start (`ResetWindow`); a sorted gallery keeps its rows, nothing tells the UI (galleries not rendered) ([controls](controls.md#galleries)).

## UI events

`Runtime.Events.cs`. `InputAsync(target, value)` (input alone, output of an input control), `ChangeAsync(target)` (`OnChange`, then `OnCheck` / `OnUncheck`), `SelectAsync(target)` (`OnSelect`; gallery: selection of the row; control of a row, or of a component in a row: also selects the row), `PickAsync(target, identities)` (choice in a list, then `OnChange` if the selection changed). Target: control or property, instance and identities of the enclosing rows, from outer to inner (`cmpA/txtNom.Text#@3`, `btnOk#@3`, `galItems#@3`). Each is an action: one batch published at the end. Returns the error (unknown target or row, failing formula).

## Canvas functions

`InvokeAsync(name, args, returnType)`: state and navigation functions, in `Runtime.cs`:

| Function | Effect |
|---|---|
| `Select` | [controls](controls.md#galleries) |
| `__Set` | writes the variable (value coerced to the variable's type) |
| `SetProperty` | typed value + `OnChange` ([controls](controls.md#input)) |
| `Reset` | control or component |
| `SubmitForm`, `NewForm`, `EditForm`, `ViewForm`, `ResetForm` | [controls](controls.md#forms) |
| `Comp.Fn` | component function ([controls](controls.md#components)) |
| `Navigate`, `Back` | `OnHidden`, history, context, `OnVisible`, timers |
| `UpdateContext` | context of the current screen |
| `Notify`, `Assert` | `Notifications`, `AssertFailures` |
| `SetFocus` | target published in the batch (`focus`) when the control can receive the focus: `TabIndex` published at 0 or more, current screen, not a gallery nor a template control outside its row; otherwise no effect, no error ([support](../support.md#focus-and-accessible-names)) |
| `Copy`, `Download`, `Print` | effect published in the batch (`Publication.Effects`, `effects` field), played by the UI |
| `Concurrent`, `Exit`, `RequestHide`, `Enable`, `Disable` | no effect |

`InvokeMoreAsync` (`Runtime.Functions.cs`):

| Functions | Details |
|---|---|
| `__Track` | records the write errors ([tables](tables.md#write-errors)) |
| `Remove`, `RemoveIf`, `UpdateIf`, `Update`, `GroupBy`, `Ungroup` | [tables](tables.md#modifications) |
| `Relate`, `Unrelate`, `Validate`, `Defaults` | [tables](tables.md) |
| `Errors`, `Revert`, `DataSourceInfo`, `RecordInfo` | [tables](tables.md#write-errors) |
| `User`, `Param` | from `RunContext` |
| `Launch` | URL built (`LaunchUrl`: parameters encoded as a query), recorded in `Launches` and published as a `launch` effect |
| `SaveData`, `LoadData`, `ClearData` | in-memory storage, specific to the case; `save` / `clear` effects for the UI, `Restore` before startup (data kept by the browser, read by `LoadData` at the collection's type) |
| `Choices` | values of the option set |
| `HashTags` | `#` + letters, digits, `_`, currency symbols (at least one letter or digit) |

Other canvas function: error `not supported by the runtime`. `Trace`: `ITracer.LogAsync` → `Traces`.

## FormulaRewriter

Rewrites the text before binding, by edits on the tree's spans:

| Source | Rewrite |
|---|---|
| `Self`, `Parent` | control name |
| `SetProperty(Ctrl.Prop, v)` | target as text |
| `Set(v, x)` (global v) | `__Set("v", x)` |
| `Filter(T, c1, c2…)` | `Filter(T, (c1) && (c2))` |
| `Choices(T.Col)` | `Choices(ShowColumns(T, Col))` |
| `Patch`, `Collect`, `Update`, `UpdateIf` on a table | `__Track("T", "Patch", …)` (`UpdateIf` → `Patch`) |
| `Patch(T, Gallery.Selected, …)`, `Collect(T, Gallery.Selected…)` | `Gallery.__Row` (row without the template controls); `Collect` into a collection that has the controls' columns: `Gallery.__Copy` (values of the controls copied) |
| comparison of controls, screens, `App.ActiveScreen` | comparison of their names |

`RewriteNames`: predicates (element, table, global variable, gallery, collection that has the columns of a gallery's controls) provided by `Runtime`.

## ControlRecord

`RecordValue` of an `Element`; `ToObject()` = element name (comparison of controls).

## Extending

- Canvas function: signature in `CanvasLibrary`, effect in `InvokeAsync` (state, navigation) or `InvokeMoreAsync` (the rest). Outside both: "not supported".
- Computed property: new case in `ComputePropertyAsync`, before the typed value.
- Rewrite: edit in `FormulaRewriter.Rewrite` + collection in `Collector`.
- Run setting: field of `RunContext`, filled by `TestLoader` or `Program`.
- Per-case state: to clear in `Reset()`.
- State read by a property: an atom, `Track` on read, `Invalidate` on each write; `CacheMatchesFullEvaluation` reports an omission.
