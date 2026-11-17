# Canvas engine

Runs a canvas app without Power Apps: loads its sources, types its formulas, evaluates them on the Power Fx interpreter, with in-memory or live data. Assembly `pp-canvas` (.NET 10, namespace `PpCanvas`), `engine/src/`.

Dependencies: Power Fx 1.8.1 (internals publicized by Krafs.Publicizer), `YamlDotNet`, `Azure.Identity`, ASP.NET Core (dev runtime only), the embedded `reference/*.json` catalog — details and couplings (pp-toolkit, Dataworld, Microsoft services, front end, tooling): [dependencies](dependencies.md). [Back](README.md)

## Flow

```
Src/*.pa.yaml + libraries/<Lib> + *.msapr ──Loading──▶ CanvasApp (Model)
tests/                  ──Testing──▶ AppTests: suites, RunContext (data, connectors, user)
CanvasApp + scripts     ──Typing (AppTypes)──▶ Config, Globals, Contexts, Tables
Runtime(app, scripts, RunContext)  : evaluates each formula, values cached with their dependencies (Execution)
                                     ◀── Data: ITableStore, IConnectorService
TestRunner ──▶ SuiteReport ──▶ console (Program) / JUnitReport
Apps.LoadAsync(path) ──▶ CanvasApp + RunContext   (CLI, or page via AppRegistry)
DevServer ──WebSocket /ws/<id>──▶ DevSession: one Runtime per UI, events ──▶ Runtime ──▶ Publication ──▶ JSON
```

## Modules

| Module | Folder / files | Doc |
|---|---|---|
| Model | `Model/` | [model](engine/model.md) |
| Loading | `Loading/` | [loading](engine/loading.md) |
| Control catalog | `reference/` (at the root of `canvas/`, embedded) | [reference](engine/reference.md) |
| Typing | `Typing/` | [typing](engine/typing.md) |
| Runtime (core, reactivity) | `Execution/Runtime.cs`, `Runtime.{Recalc,Publish,Events,Layout}`, `Lines`, `ControlRecord`, `FormulaRewriter`, `Runtime.Functions` | [runtime](engine/runtime.md) |
| Controls | `Execution/Runtime.{Controls,Galleries,Forms,Components,Timers}` | [controls](engine/controls.md) |
| Tables | `Execution/Runtime.{Data,Tables}` | [tables](engine/tables.md) |
| Delegation | `Execution/Runtime.Delegation` | [delegation](engine/delegation.md) |
| Connectors | `Loading/Wadl`, `Typing/ConnectorFunction`, `Execution/Runtime.Connectors`, `Data/{IConnectorService,ConnectorClient}` | [connectors](engine/connectors.md) |
| Row sources | `Data/` | [stores](engine/stores.md) |
| Tests and CLI | `Testing/`, `Program.cs`, `Apps.cs` | [testing](engine/testing.md) |
| Message language | `I18n.cs`, `en.json` | [conventions](#conventions) |
| Dev runtime | `Hosting/` | [hosting](engine/hosting.md) |

Tests of the engine itself: `engine/tests/` (xUnit), described in [testing](engine/testing.md#engine-tests).

## Open source Power Fx

- **Provided**: `Engine` / `RecalcEngine` (parser, typing, evaluation; `RecalcEngine` also recalculates formulas when their dependencies change, not used here), data functions (`Set`, `Collect`, `ClearCollect`, `Patch`, `Clear`; its `Remove` refuses a table and `RemoveFlags.All`: the runtime replaces it), regex and JSON (to enable in the config), values (`RecordValue`, `TableValue`…: plain containers without network, a Dataverse table is an in-memory `TableValue`).
- **Not provided**: canvas functions (effects on the environment: `Navigate`, `Notify`, `Reset`, `SubmitForm`…), control rendering. `Microsoft.PowerFx.Connectors` (OData / HTTP client to real services, without local mode) is not used: a local source plugs in through `TableValue`.

## Dependencies between layers

- `Model`: no dependency. Produced by `Loading`, read by all.
- `Loading`: depends on `Model` only.
- `Data`: depends on `Model` only.
- `Typing`: depends on `Model`. Declares `ICanvasHost` and `IConnectorHost`, which `Runtime` implements.
- `Execution`: depends on `Model`, `Typing`, `Data`.
- `Testing`: depends on everything; `Program` assembles.
- `Hosting`: depends on `Execution`, `Loading` and `Model`, and goes through `Apps` (root) to load. The only layer that assumes a host (network, real clock): the engine assumes none.

## Extension points between layers

| Interface | Declared in | Implemented by |
|---|---|---|
| `ICanvasHost` | `Typing/CanvasLibrary` | `Runtime`: runs the canvas functions |
| `IConnectorHost` | `Typing/ConnectorFunction` | `Runtime.Connectors` |
| `ITableStore` | `Data/ITableStore` | `MemoryStore`, `DataverseStore`, `TabularStore` |
| `IConnectorService` | `Data/IConnectorService` | `SimulatedConnectors`, `ConnectorClient` |
| `RunContext.Store`, `.Connectors` | `Execution/Runtime` | provided by `Program` (`--env`) or `Testing` |
| `ITracer` | Power Fx | `Runtime` (`Trace`) |

## Conventions

- Model as immutable `record`s; logical names everywhere, display names resolved at typing.
- Formulas in en-US syntax (`pa.yaml` sources), whatever the locale.
- App locale (`Runtime.Culture`): that of evaluation (`Language()`, `Text`, `Value`, `Calendar.*`) and of values converted to text; in the dev runtime, fr-FR or en-US depending on the browser ([hosting](engine/hosting.md#session)), otherwise fr-FR, the locale of the observations.
- Messages in French or English (`I18n.cs`): `T($"…")`, whose key is the French text written in the code, the English coming from `en.json` (embedded); Power Fx messages in the same language (`ErrorCulture`). Language: `CultureInfo.CurrentUICulture`, French or otherwise English; set at startup by `PP_LANG` (`fr`, `en`), otherwise by the system, and in the dev runtime by the browser language ([hosting](engine/hosting.md#session)). Whatever the language, the texts observed in Power Apps that the app reads stay in French ("Le champ « X » est obligatoire.", notified network errors): their English version remains to be observed. `node scripts/i18n-test.mjs` checks that each text is translated (`--write` adds the missing ones to `en.json`).
- Runtime-only functions: `__` prefix (`__Set`, `__Track`, `__Query`, `__Aggregate`).
- Error from a source (refused write, connector call): `RejectedException`, turned into a Power Fx error by the runtime, like a network failure. Any other exception is an engine fault: also turned into an error so as not to stop the app, but kept in `Runtime.Faults` (typing included, `AppTypes.Faults`) — the test case fails ("engine fault"), the dev runtime writes it to the log.
- Loading: all test data errors raised together, with file and line (`InvalidDataException`).

## Where to change…

| Need | Place |
|---|---|
| Canvas function | `Typing/CanvasLibrary.Functions` (signature), `Runtime.InvokeAsync` / `InvokeMoreAsync` (effect) |
| Control property | `reference/controls.json` (type, default), `Runtime.ComputePropertyAsync` (computed value) |
| State read by a property (cache, dependencies, listening UI) | `Runtime.Recalc`: atom read (`Track`) and written (`Invalidate`) |
| Behavior of an input or list control | `Inputs` and `Selections` tables of `Runtime.Controls` |
| Formula accepted by Studio, refused by the engine | `FormulaRewriter` (execution), `StudioEngine` (typing) |
| Column type | `Model.Column`, `Msapr.ColumnType` / `Cdp.Column`, `Types.Record`, `Runtime.Data` (`Value`, `Raw`), `TestData.Convert`, stores |
| Delegated function | `Runtime.Delegation`: `Rewriter.Visit`, `Builder` |
| New row source | `ITableStore` + class in `Data/`, plugged in through `RunContext.Store` |
| CLI option | `Program.cs` (reading), `Apps.cs` (effect on the context) |
| `tests/` format | `TestLoader`, `TestData`, `ConnectorData` |

## Keeping the docs up to date

Common rules — page format, home of a fact, content: [docs](README.md#rules).

- One file per module.
- Change in a module: update its file, and the "Where to change…" row if the entry point changes.
- New module: a file in `docs/fr/engine/` and its translation in `docs/en/engine/`, a row in *Modules*.
