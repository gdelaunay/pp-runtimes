# Typing

What Studio adds to the Power Fx engine, and the inference of an app's types. Used for typing; execution goes through the standard engine ([runtime](runtime.md)). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Typing/AppTypes.cs` | type inference, app symbols |
| `Typing/CanvasLibrary.cs` | canvas functions, enums, global objects, runtime functions |
| `Typing/StudioEngine.cs` | engine with Studio's rules: `Self`, `Parent`, multi-condition `Filter`, `Distinct` |
| `Typing/Types.cs` | model types → Power Fx types |
| `Typing/ConnectorFunction.cs` | connector operations → functions ([connectors](connectors.md)) |

## AppTypes

`new AppTypes(app, scripts?)`. `Script(Text, Locals?)`: formula outside any element (test step, property of `_app.yaml`); `Locals`: its own records (`TestCaseResult`…).

**Construction**:

1. `PowerFxConfig(Features.PowerFxV1)` + `Set`, mutation, RegEx, JSON, `ParseJSON`.
2. Enums: `CanvasLibrary.Enums` ∪ catalog enums, excluding the engine's enums; then Dataverse choices (`app.Data.OptionSets`, `Types.MakeOptionSet`).
3. Tables: `Types.DataSources`. Sources without type and controls outside the catalog: opaque names (`_opaque`).
4. Functions: `CanvasLibrary.AddFunctions`, connector operations (`ConnectorFunction.Create`), component functions (`ComponentFunctionInfo`, in the namespace of the definition and/or of the instance according to `FunctionScope`), user types and functions of `App.Formulas` (`Type(...)`, UDF).
5. Inference: at most `MaxPasses = 5` passes (`Infer`), stopping as soon as no type changes.
6. Final `Globals` and `Contexts`.

Frozen after construction: the dev runtime shares an app's types between its sessions, which read them in parallel.

**Outputs**: `Config`, `Globals` (`SymbolTable`: global functions and objects, tables, elements, named formulas, variables, collections; an element carries its properties readable in formulas), `Properties` (all the properties of each element, which the runtime evaluates and publishes, including those unreadable in formulas: a gallery's `TemplateSize`…), `Contexts` (context variables per screen), `Tables`, `NamedFormulas` (name, text, in order), `UserFunctions` (bodies of the user functions, whose reads the runtime records), `ItemsOf(name)` (row type of a gallery or form), `TemplateControls(gallery)` (controls of its template).

**Inference** (`Infer`): each formula is checked (`Check`) in its scope; the types are inferred from the calls in behavior formulas:

| Call | Infers |
|---|---|
| `Set(v, x)` | global variable `v` |
| `UpdateContext({…})`, `Navigate(screen, _, {…})` | the screen's context variables |
| `Collect`, `ClearCollect` (outside an app table) | collection (value → row; record → table; scalar → `Value` column) |
| named formula (`App.Formulas`) | type of the formula |
| bare "Table" or "Record" property of the catalog (`Items`, `Default`…), formula or default | type of the property; `Items`/`DataSource`: row type (`ThisItem`) |

`Merge`: first type kept, then union of the columns (records, tables) if the kind is identical. A name without known type is deferred (`Deferred`) during inference, excluded at the end. A bare "Table"/"Record" property without inferred type is absent from the record during inference if a formula may still give it (a read does not freeze a downstream type), opaque otherwise. `Known` excludes error, unknown, `Blank()`.

**Scope of a formula** (`Scope`): parameters (component function body), `Locals`, `ThisItem` (+ `IsSelected` for a gallery), the screen's context, globals. `Self` / `Parent`: `StudioEngine.SelfType` / `ParentType`.

**`Record(e)`**: record of an element = its typed `Props`; `Selected`, `LastSubmit`, `Updates` = row of the `Items` (`Selected` of a gallery: + template controls, `TemplateControls`); `__Row` of a gallery = row alone, `__Copy` = type of `Selected`; `SelectedItems`, `AllItems` = table; `App.ActiveScreen` = record of the screen + `Name`.

## CanvasLibrary

Canvas functions declared by a `Functions` table: `(Name, Min, Max, Ret, Behavior, Args)`. Those the engine does not know are added (the engine's `Remove` is removed and replaced).

`Args` codes (one per position, the last applies to the following ones):

| Code | Argument |
|---|---|
| `C` | control or screen |
| `R` | record |
| `T` / `M` | table / modified table (1st argument, copy on write) |
| `S` | simple value |
| `B` | boolean |
| `L` | condition or value evaluated per row of the 1st argument's table |
| `I` | column name as identifier (passed as text) |
| `P` | column of the 1st argument's table as identifier, otherwise record |
| `V` | record or text (`Validate`) |
| `*` | not checked |

`Ret`: `Bool`, `Text`, `Untyped`, `UntypedTable`, `TextTable`, `UserRecord`, `RowOfArg0`, `ChoicesOfArg0`, `SameAsArg0`, `SameAsLast`, `ErrorsOfArg0`, `InfoOfArg1`, `GroupedArg0`, `UngroupedArg0`.

`CanvasFunction.CheckTypes` checks each argument's position and computes the return type (`GroupBy`, `Ungroup`, `Validate`, `Errors`, `DataSourceInfo`, `Choices` have their own rules). `InvokeAsync` delegates to `ICanvasHost`.

Other elements: `Enums` (canvas enums absent from the catalog), `AddGlobals` (`Location`, `Connection`, `Acceleration`, `Compass`, `Host`), `UserRecord`, `Texts()`, `AddRuntimeFunctions` (`__Set`, `__Track`, `__Validate`, `Calendar.*`, `Clock.*`).

## StudioEngine

`Engine` whose `CreateResolver` exposes `Self` and `Parent` (`CurrentControl`), and whose built-in functions replace `Filter` with `CanvasFilter` (n boolean conditions) and add `Distinct`. `Current`, `SelfType`, `ParentType`: scope of the current formula (one at a time).

## Types

- `Property(type, enums)`: catalog type → `FormulaType`; `Theme`: modern theme; `Enum:Font` → text (the theme value is a CSS list, see [support](../support.md#navigation-and-app)); unknown: `Opaque` (`UntypedObject`). `Table` and `Record` without columns fall into this fallback, but their schema comes from the app's data, not from the control (`ModernCombobox.Items` is `ComboBoxSample` by default and a Dataverse table in a real app): `AppTypes` infers the type of their formula (or of their catalog default) and declares it instead of the fallback (`TableProperty`), for the 71 `Table` and 82 `Record` properties of the catalog. Without inferred type, the opaque fallback remains — a formula that does not fit it ends in a published error.
- `ThemeValue(theme)`: the values of a modern theme — ramp of 16 shades by `BrandPalette.Ramp` (port of the Fluent UI v9 Theme Designer computation, luminance anchor table embedded in `reference/hue-snapping.json`; primary color lock: mix with black and white by steps of 10 %; adjusted shades of the archive applied on the computed ramp), `PrimaryForeground` chosen by contrast, font: the archive's CSS list, as text. The computation and these mechanisms: [Fluent theme computation](../fluent-theme-calcul.md).
- `MakeOptionSet(name, values, boolean?)`: option set (`BooleanOptionSet`: convertible to boolean).
- `DataSources(sources, optionSets)`: typed table per source, display names. Lookups and 1-N relationships followed over `LinkDepth = 4` levels; types built in advance (lazy types make `Patch` loop). Link to an absent or polymorphic table: empty record or table.
- Column → type: `Image` (`Full`, `Value`), `File` (`FileName`, `Value`), `Choice` → option set, `Choices` → table of `Value`, `Record` / `Table` → from `Fields`.

## Extending

- New canvas function: a row in `CanvasLibrary.Functions`; specific type rules in `CanvasFunction.CheckTypes`; effect in the runtime ([runtime](runtime.md)).
- New enum: `CanvasLibrary.Enums` (or catalog).
- New column type: `Types.Record`.
- New global object: `CanvasLibrary.AddGlobals` (type) and reading in the runtime.
