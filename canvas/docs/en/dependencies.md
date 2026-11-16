# Engine dependencies

Everything `engine/` depends on, and how. The engine has one property that governs the rest: **it assumes no host** — no network to a UI, no files, no real clock, no process. Everything that goes in or out goes through `RunContext` ([runtime](engine/runtime.md#runcontext)), and only `Hosting/` assumes a host. No dependency is therefore mandatory at run time: an engine started on test data touches neither network, nor Microsoft service, nor front end. [Back](README.md)

## At a glance

| Dependency | Nature | Mandatory? | Confined to |
|---|---|---|---|
| Power Fx 1.8.1 (`Core`, `Interpreter`, `Json`) | NuGet package, MIT | yes, at the core | `Typing/`, `Execution/` |
| Krafs.Publicizer 2.3.0 | NuGet package, build | yes (access to Power Fx internals) | `PpCanvas.csproj` |
| YamlDotNet 18.1 | NuGet package | yes, for reading | `Loading/`, `Testing/` |
| ASP.NET Core (Kestrel) | framework reference | `dev` only | `Hosting/` |
| Azure.Identity 1.21.0 | NuGet package | live mode (`--env`) only | `Data/TokenHandler.cs` |
| `reference/*.json` (except `icons-rendered.json`, source observation of the front end's icons) | embedded resources (copies: pp-toolkit, `microsoft/fluentui`) | yes, at loading and typing | `Loading/Catalog.cs`, `Typing/BrandPalette.cs` |
| `en.json` | embedded resource | yes, for English messages | `I18n.cs` |
| `frontend/react/dist` | embedded resource | `dev` only | `Hosting/WebAssets.cs` |
| Node.js / Vite | front end build, never run by the engine | no | `frontend/react`, `publish.mjs` |
| .NET 10 SDK | build tool | yes (except published binary) | — |
| pp-toolkit | formats and artifacts, no code | indirect | see [§ pp-toolkit](#pp-toolkit) |
| Dataworld (`database/`) | OData protocol, no code | no (`--dataverse`) | `Data/DataverseStore.cs` |
| Microsoft services | HTTP, no code | no (`--env`) | `Data/` |
| React front end | WebSocket protocol, no code | no | `Hosting/DevSession.cs` |
| xUnit 2.9.3 | NuGet package | tests only | `engine/tests/` |

## NuGet packages

`engine/src/PpCanvas.csproj`, .NET 10, assembly `pp-canvas`, namespace `PpCanvas`.

| Package | Version | Use |
|---|---|---|
| `Microsoft.PowerFx.Core` | 1.8.1 | parser, typing, `DType`, IR, binding |
| `Microsoft.PowerFx.Interpreter` | 1.8.1 | `RecalcEngine`, evaluation, values (`RecordValue`, `TableValue`), data functions |
| `Microsoft.PowerFx.Json` | 1.8.1 | `ParseJSON`, untyped object of connector responses |
| `Krafs.Publicizer` | 2.3.0 | makes the internals of the three above public (`PrivateAssets=all`, build only) |
| `YamlDotNet` | 18.1 | reading `Src/*.pa.yaml`, `tests/*.yaml`, `tests/data/*`, `tests/connectors/*` |
| `Azure.Identity` | 1.21.0 | `DefaultAzureCredential`, OAuth tokens of the live mode |
| `Microsoft.AspNetCore.App` | (framework) | Kestrel, WebSocket, host HTTP — dev runtime only |

`InternalsVisibleTo PpCanvas.Tests`.

### What is not used

- **`Microsoft.PowerFx.Connectors`** (OData/HTTP client to real services): deliberately left out. Sources plug in through `ITableStore` ([stores](engine/stores.md)), which keeps control over delegation and allows the mocked mode.
- **`RecalcEngine`'s recalculation**: `SetFormula` is not called. Power Fx only knows top-level names — no gallery row, no component instance, no control state —; the runtime tracks its own dependencies ([reactivity](engine/runtime.md#reactivity)). The `Engine` only serves to expose the implemented functions.

### Power Fx and its internals

`Krafs.Publicizer` opens the internals of `Core`, `Interpreter` and `Json`. This is what allows declaring the canvas functions at typing (`Typing/CanvasLibrary`, `Typing/ConnectorFunction`), intercepting the IR for delegation (`Execution/Runtime.Delegation`) and building local tables.

**Measured surface**: removing the `<Publicize>` items from the `.csproj` gives 264 compilation errors on **26 internal types**.

| Family | Types | Use |
|---|---|---|
| IR, delegation | `IntermediateNode`, `IRTransform`, `RewritingIRVisitor<,>`, `CallNode`, `BinaryOpNode`, `BinaryOpKind`, `ScopeAccessNode`, `ScopeSymbol` | `Execution/Runtime.Delegation`: formula → delegated query |
| Typing, values | `DType`, `DKind`, `TexlBinding`, `BuiltinFunction`, `FilterFunctionBase`, `CheckTypesContext`, `ParseUserDefinitionResult`, `TexlStrings`, `InMemoryTableValue` | `Typing/`, `Execution/Runtime.Data`, `Runtime.Tables`: canvas functions, types, local tables |
| Name resolution | `INameResolver`, `NameLookupInfo`, `IErrorContainer`, `ComposedReadOnlySymbolTable` | `Typing/AppTypes`: the app's elements as Power Fx symbols |
| Host integration | `IExternalControl`, `IExternalControlTemplate`, `IExternalEntity`, `IExternalOptionSet`, `IExternalRule` | `Typing/StudioEngine`, `AppTypes`: the "canvas host" contract |

Add to this `RecordValue.TryGetField` / `TryGetFieldAsync`, `protected` in the public surface and overridden with a widened accessibility by `ControlRecord`, `LinkedRecord` and `RecordView`: the "a control is a Power Fx value" mechanism does not compile without the internals either.

**Version 1.8.1 pinned.** The coupling is on implementation details: a version upgrade is a project, not a bump — all the more so as the known differences with Studio are observed and worked around (for example `Patch` of a row not found succeeds without writing anything, [support](support.md)). Power Fx backward compatibility is excellent: the risk is not breakage, it is falling behind. The version is the `PowerFxVersion` property of the `.csproj`; `scripts/powerfx-latest.sh` (CI, every Monday) runs the tests with the latest one published on nuget.org to measure the gap. Making these members public in a fork, or upstreaming the `IExternal*` family and the `IRTransform` hook, is in the [ROADMAP](../../ROADMAP.md#plus-tard).

## Embedded resources

Three sets of files are compiled into the assembly and read in memory — nothing is read from disk at run time.

| Resource | Logical name | Read by |
|---|---|---|
| `reference/controls.json`, `reference/app-screen.json` | `reference/<name>` | `Loading/Catalog.cs` |
| `reference/hue-snapping.json` | `reference/<name>` | `Typing/BrandPalette.cs` ([origin](engine/reference.md)) |
| `en.json` | `i18n/en.json` | `I18n.cs` |
| `frontend/react/dist/**` | `web/<path>` | `Hosting/WebAssets.cs` |

The catalog and the front end are closed tables (path → content): no path traversal is possible, an unknown path answers "absent" (`Catalog` throws, `WebAssets` answers 404).

## pp-toolkit

**No code reference, no network call, nothing that can be missing at run time.** Five couplings, all by format or artifact.

| # | What comes from pp-toolkit | Where it is read | What it governs |
|---|---|---|---|
| 1 | `reference/controls.json`, `reference/app-screen.json` — copies of `pp-toolkit/reference/controls/` | `Loading/Catalog` (embedded) | Property types and defaults of the 113 controls, of `App` and `Screen`: the typing of any app |
| 2 | Project layout `libraries/<Lib>/Src/Components/*.pa.yaml` | `Loading/AppLoader.LibraryRoots`, default `<app>/../../libraries`, otherwise `--libraries` | Library components: typing and execution. Not found → opaque instances, without error |
| 3 | Test data format `tests/data/*.yaml`, `*.csv` — `pp data` format, spec `docs/en/data.md` | `Testing/TestData` | Feeding the in-memory tables |
| 4 | Test Studio test format `tests/*.yaml` — spec `docs/en/tests.md` | `Testing/TestLoader` | `test` command, JUnit report, CI. Local extensions: `_app.yaml`, `_runtime.yaml` |
| 5 | Fixtures `TestStudio`, `Dataverse` — copies of pp-toolkit apps | `engine/tests/fixtures/apps/` | Engine test coverage |

**Provenance of the catalog**: Studio's `canvas-authoring` MCP (`describe_control`) → `raw/*.md` → `scripts/controls-parse.mjs` (pp-toolkit) → copy here. `app-screen.json` is written by hand, the MCP describing neither `App` nor `Screen`. Details and regeneration: [reference](engine/reference.md).

**Correction rule.** A missing or wrongly typed property is fixed at the source (pp-toolkit), not in the copy. Two limits to this rule:

- Regenerating requires the .NET 10 SDK via `dnx` and an app open in Studio with co-authoring enabled.
- When the MCP describes nothing, upstream has nothing to give: the fix is then local. The type vocabulary is already extended in this case (`Table(Value: Number)` for `App.SizeBreakpoints`, understood by `Typing/Types.Property`).

**Other links**: the engine is a fork of the pp-toolkit test runtime (commit `8534f58`, November 2026), the two evolve separately; exporting an app outside a solution (writing `manifest.json` + `.msapp`) remains to be produced on the pp-toolkit side, the reading being done here; a snapshot is in `_upstream/pp-toolkit/`, and `pa-cli/src/pa_cli/licensing.py` serves as reference for license questions.

## Dataworld (`database/`)

Separate local service on SQLite that answers like the Dataverse Web API. **Zero code reference between the two**: the runtime uses its usual `DataverseStore`, pointed by `--dataverse <url>`.

- Shared contract: OData v4 protocol on `/api/data/v9.2/` and Dataverse error semantics. No authentication on the Dataworld side (local address: no token).
- Shared format: the `.msapr`. Dataworld takes the table schema from it, the runtime the typing ([loading](engine/loading.md)).
- Dataworld also serves as an **observation reference** for N-N relationship semantics, measured against it ([stores](engine/stores.md#n-n-relationships)).
- **One runtime limit comes from Dataworld**: neither `$expand` of an N-N navigation, nor lambda filter (`any` / `all`) — hence a filter on an N-N column not delegable here (does Power Apps delegate it? to observe) ([delegation](engine/delegation.md)).
- Default port 5555. Dataworld is also driven by pp-toolkit (`pp data`), the two dependencies overlap.

## Microsoft services

All optional, reached only in **live mode** (`--env <url>`). No business SDK: `HttpClient`. The Dataverse Web API is documented; the Power Apps API and the API Hub are not publicly documented (addresses and shapes observed on Studio and the player) and can change without notice.

| Service | Address | Use |
|---|---|---|
| Dataverse | `<org>.crm.dynamics.com/api/data/v9.2/` | tables, writes, N-N relationships, metadata (`Data/Dataverse.cs`, `DataverseStore.cs`) |
| Power Apps API | `service.powerapps.com` | `primaryRuntimeUrl` of a connector API, environment connections (`Data/Connections.cs`) |
| API Hub | `apihub.azure.com` | calls of action and tabular connectors (`Data/ConnectorClient.cs`, `TabularStore.cs`) |
| Entra ID | via `DefaultAzureCredential` | OAuth tokens (`Data/TokenHandler.cs`) |

**Authentication**: `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` in CI; `az` session in development. Token kept until 5 minutes before expiry. In CI, an application user has no OAuth connection for action connectors ([support](support.md)).

**Tabular connectors**: SharePoint in OData v3, SQL Server and Excel in OData v4 — same `TabularStore`, two dialects ([stores](engine/stores.md#tabularstore)).

**Microsoft input formats**: the loader's four app shapes ([loading](engine/loading.md#app-shapes)), the `.msapr` and the connectors' WADL. The runtime reads them, it does not produce them.

**Known constraints**: connector operations with a binary body not supported ([support](support.md#connectors)); live, the data is not reset between cases ([tests](tests.md#running)); plugging Dataverse in live entails capacity billing on the customer side ([ROADMAP](../../ROADMAP.md#et-autour-prospectif)).

## Front end

**The engine does not depend on the front end.** The link is a JSON protocol over WebSocket, documented as a contract for any consumer ([protocol](protocol.md)) — a second front end (htmx + Fluent Web Components) is planned in the [ROADMAP](../../ROADMAP.md#plus-tard) without changing the engine.

- **At run time** (`dev` only): the [protocol](protocol.md) messages. The front end computes nothing, has no catalog, anticipates no state.
- **At build time**: `frontend/react/dist` is embedded under `web/…` if it exists — the engine never builds it (no npm in its build). A distribution convenience, not a run-time dependency; `node publish.mjs` builds the front end before publishing to guarantee an up-to-date embedded one, `-p:IncludeFrontend=false` excludes it ([hosting](engine/hosting.md#served-front-end)).
- **In front end development**: Vite (port 5173) serves the page and proxies `/ws`, `/app`, `/fs`, `/media` to the engine (port 5180) — two ways, a single origin for the front end.

The front end's own dependencies (React 19, Fluent UI v9, Vite, Vitest) are described in [frontend](frontend.md).

## Build and tooling

| Tool | Required for | Avoidable? |
|---|---|---|
| .NET 10 SDK | compiling, `dotnet run`, `dotnet test` | no, except with the published binary |
| Node.js + npm | building the front end | yes: the engine build never runs npm; without `dist`, `dev` starts and says what to build ([hosting](engine/hosting.md#served-front-end)) |
| `npm install` / `npm run build` | front end | by hand in `frontend/react`, or `node publish.mjs` (release) |

**Publishing**: `node publish.mjs` builds the front end then publishes the binary that embeds it (`--no-front`: without front end, without npm); `dotnet publish engine/src -c Release` publishes as is (the existing `dist` is embedded, `-p:IncludeFrontend=false` to exclude it). Standalone single-file binary, self-contained, compressed, embedded symbols, ~52 MB on win-x64. The machine's RID by default, `-r <rid>` for another target.

**Trimming disabled**: Power Fx, YamlDotNet and Publicizer use reflection. Its targeted reopening remains to be tried ([ROADMAP](../../ROADMAP.md#distribution)).

## Engine tests

`engine/tests/PpCanvas.Tests.csproj`, project reference to `../src/PpCanvas.csproj` (which declares `InternalsVisibleTo PpCanvas.Tests`).

| Package | Version |
|---|---|
| `xunit` | 2.9.3 |
| `xunit.runner.visualstudio` | 3.1.4 |
| `Microsoft.NET.Test.Sdk` | 17.14.1 |

Fixtures in `engine/tests/fixtures/`: 12 unpacked apps, a lone `.msapp`, an export folder and its `.zip`, and the component libraries — copied to the output. The live tests (`DataverseTests`, `SharePointTests`, `TabularTests`, `DataverseN2NTests`, `Live.cs`) call real services or Dataworld and are excluded by default ([testing](engine/testing.md#engine-tests)).

## Internal dependencies between layers

Reminder of the graph, checked on the `using` directives — details and extension points in [engine](engine.md#dependencies-between-layers).

```
Model  (no dependency)
  ↑
Loading → Model            Data → Model            Typing → Model
                             ↑                         ↑
              Execution → Model, Typing, Data ─────────┘
                 ↑
    Hosting → Execution, Loading, Model
    Testing → all (Loading, Typing, Execution, Data, Model)
                 ↑
              Program
```

`Apps.cs` (root, shared by the CLI and by `Hosting/AppRegistry`) depends on `Loading`, `Testing`, `Data`, `Execution` and `Model`: it is the single loading path described in [hosting](engine/hosting.md#host-http).

`Hosting/` is the only layer that assumes a host (network, real clock). This is what makes the WASM runtime in production possible without a rewrite ([ROADMAP](../../ROADMAP.md#plus-tard)): `Azure.Identity` would be replaced there by MSAL.js, and the media served otherwise than by `GET /media/<id>/<name>`.

## Adding or replacing a dependency

| Need | Where |
|---|---|
| New row source | `ITableStore` class in `Data/`, plugged in through `RunContext.Store` — no dependency added to the engine |
| New connector transport | implementation of `IConnectorService`, provided by `RunContext.Connectors` |
| New front end | second consumer of the [protocol](protocol.md) — the engine does not change |
| New delegated condition | `Condition` in `Data/TableQuery.cs` + translation in the **three** stores (`MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter`), which must stay equivalent ([stores](engine/stores.md#extending)) |
| New column type | read/write conversions in each store, plus the six other places listed in [engine](engine.md#where-to-change) |
| New control property | fix the catalog at the source (pp-toolkit), not in the copy ([reference](engine/reference.md)) |
| New app input format | `Loading/`, then `Apps.LoadAsync` — the CLI, `dev <app>`, the browsing panel and the drop share this path |
| Upgrading Power Fx | plan the project: 26 internal types used (table above), plus the accessibility of `RecordValue.TryGetField`, and the behavior differences with Studio to observe again |
