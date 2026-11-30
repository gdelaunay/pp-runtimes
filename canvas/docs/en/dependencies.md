# Host dependencies

Everything `engine/` depends on, and how. The host has a single dependency that governs the rest: **the engine comes from a package**, [`Pp.Canvas`](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas). Nothing of canvas semantics is written here: the host plugs the library's ports (`RunContext`, `ITableStore`, `IConnectorService`, `IChoiceValues`) onto real host capabilities — network, files, server, output format — and serves a UI. [Back](README.md)

## At a glance

| Dependency | Nature | Required? | Confined to |
|---|---|---|---|
| `Pp.Canvas` 0.1.2 | NuGet package (Forgejo feed), MIT | yes, it is the engine | `PpCanvas.csproj` |
| `Pp.Canvas.Fixtures` 0.1.2 | content package (Forgejo feed) | tests only | `engine/tests/` |
| `Pp.PowerFx.*` 1.8.1-pp.2, `YamlDotNet` | transitive through the library | yes, through it | — (no direct reference here) |
| `Azure.Identity` 1.21.0 | NuGet package | live mode (`--env`) only | `Data/TokenHandler.cs`, `Apps.cs` |
| ASP.NET Core (Kestrel) | framework reference | `dev` only | `Hosting/` |
| Forgejo feed | NuGet source (`nuget.config`) | yes, at restore | see [§ The Forgejo feed](#the-forgejo-feed) |
| `en.json` | embedded resource | yes, for the host's English messages | `I18n.cs` |
| `frontend/react/dist` | embedded resource | `dev` only | `Hosting/WebAssets.cs` |
| Node.js / Vite | front end build, never launched by the host | no | `frontend/react`, `publish.mjs` |
| .NET 10 SDK | build tool | yes (except the published binary) | — |
| Dataworld | OData protocol, no code | no (`--dataverse`) | `Data/DataverseStore.cs` |
| Microsoft services | HTTP, no code | no (`--env`) | `Data/` |
| React front end | WebSocket protocol, no code | no | `Hosting/DevSession.cs` |
| xUnit 2.9.3 | NuGet package | tests only | `engine/tests/` |
| pp-toolkit | formats and licensing reference, no code | no | see [§ pp-toolkit](#pp-toolkit) |

## The Forgejo feed

`nuget.config` (repository root) declares two sources and a mapping table: `nuget.org` for everything, `gdelaunay`'s Forgejo feed for `Pp.*` only. Without access to that feed nothing restores: no build, no tests. The repository's packages exist only there — no publication on nuget.org.

**Pinned versions.** `Pp.Canvas` and `Pp.Canvas.Fixtures` are referenced at an exact version (`[0.1.4]`), never a range: a new version — including a `-pp` or `-patch` fix from the feed — goes through a review of the library's diff, then an explicit bump here. Both packages carry the same number (single release gate on the library side).

**Name contract.** The library and the fork open their internals to the `pp-canvas-runtime` and `PpCanvas.Tests` assemblies (`InternalsVisibleTo`): renaming the executable or the test project breaks access, which is an API change of the library.

## NuGet packages

`engine/src/PpCanvas.csproj`, .NET 10, assembly `pp-canvas-runtime`, namespace `PpCanvas`.

| Package | Version | Use |
|---|---|---|
| `Pp.Canvas` | `[0.1.4]` | engine: loading, typing, reactive evaluation, Test Studio, embedded catalog |
| `Azure.Identity` | 1.21.0 | `DefaultAzureCredential`, live-mode OAuth tokens |
| `Microsoft.AspNetCore.App` | (framework) | Kestrel, WebSocket, host HTTP — dev runtime only |

`InternalsVisibleTo PpCanvas.Tests`. `PpCanvas.Tests` adds `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk` 17.14.1 and `Pp.Canvas.Fixtures` `[0.1.2]`.

**What the host does not do**: it publicizes nothing (Krafs.Publicizer is not here) and does not reference Power Fx directly — reaching Power Fx internals is a matter for the library and the [fork](https://forgejo.gdelaunay.fr/gdelaunay/pp-power-fx), documented in the library's own dependencies.

## Embedded resources

Two sets of files are compiled into the assembly and read from memory — nothing is read from disk at run time.

| Resource | Logical name | Read by |
|---|---|---|
| `en.json` (host messages) | `i18n/en.json` | `I18n.cs`, added to the library's catalog at startup |
| `frontend/react/dist/**` | `web/<path>` | `Hosting/WebAssets.cs` |

Both are closed tables (path → content): no path traversal is possible, an unknown path answers "absent" (`WebAssets` answers 404). The control catalog and the theme anchor table are no longer here: the library embeds them in `Pp.Canvas.dll`.

## The catalog comes from the package

The catalog followed the engine: **no copy is maintained here**. `Pp.Canvas` delivers it two ways:

| Way | Content | Read by |
|---|---|---|
| resource embedded in `Pp.Canvas.dll` | `reference/controls.json`, `reference/app-screen.json`, `reference/hue-snapping.json` | the engine (`Loading/Catalog`, `Typing/BrandPalette`) |
| loose files (`contentFiles`, copied to the project's output) | `reference/controls.json`, `reference/app-screen.json`, `reference/studio/insert-pane.json` | the front end's conformance tests (`catalog.test.ts`, `render.test.tsx`, through `catalog-file.ts`); Studio's Insert pane for a future editor |

The file way exists because Node cannot read an embedded resource: `npm test` first builds the project that references `Pp.Canvas` (the `pretest` script), which restores the package, then reads `<output>/reference/controls.json`. `PP_CANVAS_CATALOG` gives another path (another build configuration, another machine).

## pp-toolkit

**No code reference, no network call, nothing that could be missing at run time.**

- The formats the host reads (`pa.yaml` sources, `.msapr`, WADL, `tests/`) are read **by the library**; their coupling to pp-toolkit is documented with it.
- The app and component-library fixtures come from the `Pp.Canvas.Fixtures` package: the source is the library's repository.
- `pa-cli/src/pa_cli/licensing.py` from the upstream repository serves as the reference for licensing questions ([root README](../../../README.en.md)).

**Provenance**: the engine was extracted from this repository into `pp-canvas` (November 2026), where it evolves alone; the host and the library share an author but have two repositories, two CIs and two publications.

## Dataworld (external service)

A separate local service on SQLite that answers like the Dataverse Web API. It has its own repository, [`pp-dataworld`](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld) (`.NET` tool `Pp.Dataworld` on the Forgejo feed), where its documentation and its tests live: this repository no longer builds or runs it. **Zero code reference between the two**: the host uses its usual `DataverseStore`, pointed by `--dataverse <url>`.

- Shared contract: OData v4 protocol over `/api/data/v9.2/` and Dataverse error semantics. No authentication on the Dataworld side (local address: no token).
- Shared format: the `.msapr`. Dataworld takes the tables' schema from it, the engine takes the typing.
- Dataworld also serves as **observation reference** for many-to-many semantics, measured against it ([data](data.md#many-to-many-relations)).
- Dataworld translates neither `$expand` of an N-N navigation nor a lambda filter (`any` / `all`): no consequence, Studio refuses an N-N column in a condition.
- Default port 5555. The contract stays documented here ([data](data.md#many-to-many-relations)), but the host's live tests run against an instance the developer starts themselves ([testing](testing.md#host-tests)). Dataworld is also driven by pp-toolkit (`pp data`).

## Microsoft services

All optional, reached only in **live mode** (`--env <url>`). No business SDK: `HttpClient`. The Dataverse Web API is documented; the Power Apps API and the API Hub are not publicly (addresses and shapes observed on Studio and the player) and may change without notice.

| Service | Address | Use |
|---|---|---|
| Dataverse | `<org>.crm.dynamics.com/api/data/v9.2/` | tables, writes, N-N relations, metadata (`Data/Dataverse.cs`, `DataverseStore.cs`) |
| Power Apps API | `service.powerapps.com` | a connector API's `primaryRuntimeUrl`, environment connections (`Data/Connections.cs`) |
| API Hub | `apihub.azure.com` | action and tabular connector calls (`Data/ConnectorClient.cs`, `TabularStore.cs`) |
| Entra ID | via `DefaultAzureCredential` | OAuth tokens (`Data/TokenHandler.cs`) |

**Authentication**: `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` in CI; `az` session in dev. Token kept until 5 minutes before expiry. In CI, an application user has no OAuth connection for action connectors.

**Microsoft input formats**: the four app shapes, the `.msapr` and connectors' WADL — read by the library, opened by the host ([README](../../README.en.md#the-app)). The whole is a reader, never a producer.

**Known constraints**: live, data is not reset between cases; connecting Dataverse live incurs capacity-based billing on the customer side ([ROADMAP](../../ROADMAP.md#et-autour-prospectif)).

## Front end

**The host does not depend on the front end to run.** The link is a JSON protocol over WebSocket, documented as a contract for any consumer ([protocol](protocol.md)) — the separated front end will be a second consumer of it ([ROADMAP](../../ROADMAP.md#sortie-de-ce-dépôt)).

- **At run time** (`dev` only): the [protocol](protocol.md) messages. The front end computes nothing, holds no catalog, anticipates no state.
- **At build time**: `frontend/react/dist` is embedded under `web/…` if it exists — the host never builds it (no npm in its build). A distribution convenience, not a runtime dependency; `node publish.mjs` builds the front end before publishing to keep the embedded copy current, `-p:IncludeFrontend=false` excludes it ([hosting](hosting.md#served-front-end)).
- **In front end development**: Vite (port 5173) serves the page and proxies `/ws`, `/app`, `/fs`, `/media`, `/blob` to the engine (port 5180) — two paths, one origin for the front end.

The front end's own dependencies (React 19, Fluent UI v9, Vite, Vitest) are described in [frontend](frontend.md).

## Build and tooling

| Tool | Required for | Avoidable? |
|---|---|---|
| .NET 10 SDK | compiling, `dotnet run`, `dotnet test` | no, except with the published binary |
| access to the Forgejo feed | restoring `Pp.Canvas` | no: the engine is not in this repository |
| Node.js + npm | building the front end | yes: the host's build never launches npm; without `dist`, `dev` starts and says what to build ([hosting](hosting.md#served-front-end)) |
| `npm ci` / `npm run build` | front end | by hand in `frontend/react`, or `node publish.mjs` (release) |
| `node scripts/i18n-test.mjs` | checking translations (CI) | untranslated texts are added by `--write` |

**Publication**: `node publish.mjs` builds the front end then publishes the binary embedding it (`--no-front`: without the front end, without npm); `dotnet publish engine/src -c Release` publishes as is (the existing `dist` is embedded, `-p:IncludeFrontend=false` to exclude it). Self-contained single-file binary, compressed, embedded symbols, ~20 MB on win-x64. Machine RID by default, `-r <rid>` for another target.

**Partial trimming** (`TrimMode=partial`): only the framework is pruned. `Pp.Canvas`, the Power Fx fork, `YamlDotNet` and Azure, which use reflection, are kept whole (`TrimmerRootAssembly`), as is reflection-based JSON serialization; the test suite run on the published binary is the proof.

## Internal dependencies in the host

```
Pp.Canvas library (Model, Loading, Typing, Execution, Testing, Data — ports)
      ↑
Program (CLI) ──▶ Apps (loading) ──▶ Data (stores, connectors, tokens)
      │                                      ↑
      └──▶ Hosting (dev server) ─────────────┘
```

- `Apps.cs` is the single loading path: `Program` (`test`, `dev <app>`) and `Hosting/AppRegistry` (an app opened from the page) both go through it.
- `Data/` depends only on the library's types: it implements its ports.
- `Hosting/` is the only layer assuming a network and a disk; it is also the only one depending on ASP.NET Core.
- A new consumer of the engine (pp-studio, a WebAssembly runtime) takes `Apps.cs` and `Data/`, and replaces `Hosting/`.

## Adding or replacing a dependency

| Need | Where |
|---|---|
| New engine version | bump `[0.1.2]` after reading the library's diff, then `dotnet test canvas/engine` and the live suite |
| New row source | a class in `Data/` + plugged in `Apps.LoadAsync` ([data](data.md#extending)) |
| New connector transport | an `IConnectorService` implementation provided by `RunContext.Connectors` |
| New front end | a second consumer of the [protocol](protocol.md) — the host does not change |
| New app input format | in the library; here only `Apps.cs` and the folder browser |
| New package | `engine/src/PpCanvas.csproj` (runtime) or `engine/tests/PpCanvas.Tests.csproj` (build), pinned version, and a row here |
