# Canvas runtime

[French](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/canvas/README.md)

Local execution of Power Apps canvas apps, outside the Microsoft cloud, on the open source Power Fx interpreter (MIT).

Independent project, not affiliated with or endorsed by Microsoft; behaviors documented by observation, for interoperability ([root README](../README.en.md)).

The **engine** — loading an exported app, typing its formulas like Studio, reactive evaluation, Test Studio suites — is the [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), consumed as a NuGet package. This repository holds what surrounds it: the **host** (`pp-canvas-runtime` CLI, network data sources, dev runtime) and the React **front end** that displays the app in a browser.

The runtime loads an exported app (`Src/*.pa.yaml`, `*.msapr`), types its formulas like Studio, and runs its **Test Studio tests** in a terminal or in CI, with in-memory test data or the data of a real environment. The dev runtime serves its page to a browser, lets you choose the app to open there, and serves it the app's state over WebSocket, on the same origin; what comes next: [ROADMAP](ROADMAP.md) (in French).

## What it does

- Input, choice lists, galleries (nested), forms, local and library components, timers, navigation, named formulas, sample data created by Studio (`ComboBoxSample`).
- Dataverse tables and tabular connectors (SharePoint, SQL Server, Excel): cache, writes, constraints, lookups, relationships, delegation.
- Action connectors (Office 365, custom), mocked or live.
- Canvas functions with side effects (`Patch`, `Collect`, `SubmitForm`, `Navigate`, `Errors`, `Validate`…).
- Reactivity: property values cached with their dependencies, `OnUpdate` for a listening UI ([details](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/runtime.md)).
- JUnit report for CI.
- Rendering in a browser (dev runtime + React front end): current screen, classic and modern controls ([list](docs/en/support.md)), click, input and focus (`SetFocus`, tabbing, accessible names), app theme, viewport scaled (Fixed) or at its own size (Responsive).

Each behavior is the one of Power Apps, taken from the Microsoft docs or checked in Studio: engine limits in the [library support page](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md), rendering limits in [docs/en/support.md](docs/en/support.md).

## Quickstart

`MyApp` is the path (from `canvas/`, or absolute) of an app: **unpacked** folder (`Src/*.pa.yaml`, produced by `pac unpack`), `.msapp` exported from Studio read as is, classic export folder or its `.zip` ([format](#the-app)).

Without an SDK or a build: the binary published on the [release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) stands alone — it is standalone and already carries the built front end.

```
pp-canvas-runtime                    # alone: dev, the page opens in the browser
pp-canvas-runtime dev MyApp       # the page on http://localhost:5180
pp-canvas-runtime test MyApp      # the app's Test Studio suites
```

Three targets: `win-x64` (`.exe`), `linux-x64`, `osx-arm64`; nothing to install, .NET is not required. Unsigned: on Windows, the first launch waits for the antivirus scan.

From the repository, run an app in a browser (prerequisites: .NET 10 SDK, access to the [Forgejo NuGet feed](https://forgejo.gdelaunay.fr/gdelaunay/-/packages) to restore `Pp.Canvas`, and Node.js for the front end):

```
cd frontend/react && npm ci && npm run build && cd ../..   # front end, once: it is not in Git
dotnet run --project engine/src -- dev                     # or: dev MyApp, to open it directly
```

The engine serves its page on `http://localhost:5180`: with no app on the command line, it offers to open one — pasted path, folder browser, or an app already open. With `dev MyApp`, the app is opened at startup and the page shows it directly. The front end (`frontend/react/dist/`) is embedded if it exists at build time; the engine never builds it. Without an embedded front end, `dev` still starts and says what to build. To work on the front end with hot reload: `node dev.mjs` (engine + Vite).

Run its Test Studio tests (.NET 10 SDK alone, or the binary):

```
dotnet run --project engine/src -- test MyApp
```

## The app

An app is an unpacked folder (`pac unpack myapp.msapp`) with its sources and its tests; the runtime also reads the `.msapp` as is and the classic export folder — the archive then carries neither `tests/` nor `libraries/`:

```
MyApp/
  Src/*.pa.yaml            Studio sources
  MyApp.msapr              (optional) data sources, connectors
  tests/
    projects.yaml          one suite per file
    data/projects.yaml     test rows
    connectors/*.yaml      mocked responses
```

An app's library components are read from `<app>/../../libraries/<Lib>/Src/Components/*.pa.yaml` (layout of a pp-toolkit project), or from the `--libraries` folder.

## Tests

```yaml
# tests/projects.yaml
Suite: Projects
Cases:
  - Name: Creation
    Steps:
      - SetProperty(txtName.Text, "Alpha")
      - Select(btnCreate)
      - Assert(CountRows(Projects) = 1)
```

```
Projects
  ✓ Creation

1 passed, 0 failed
```

Exit code: 0 all passed, 1 a case fails, 2 loading impossible. Test format, data, mocked responses, live mode, CI: [library docs](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/tests.md); CLI, JUnit report and host tests: [docs/en/testing.md](docs/en/testing.md).

## Commands

Prerequisite: .NET 10 SDK and access to the Forgejo feed (except for the published binary). `…` = `dotnet run --project engine/src` (or the `pp-canvas-runtime` binary). Messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language; the page follows the browser language.

| Command | Effect |
|---|---|
| `… -- test <app> --junit report.xml` | + JUnit report |
| `… -- test <app> --env https://<org>.crm.dynamics.com` | live tables, lists and connectors |
| `… -- test <app> --dataverse <url>` | Dataverse tables only (an environment or a local Dataworld instance) |
| `… -- test <app> --libraries <folder>` | library components read from this folder |
| `… -- --version` | runtime version |
| `… -- dev [<app>] [--port 5180]` | dev runtime: serves the built front end on `GET /`, on the same origin as its HTTP and its WebSocket. Without `<app>`, the page opens empty and "Change app" shows the browsing panel (`GET /fs`: folders and `.msapp`) to open an app by its path (`POST /app`) or reload it (`POST /app/<id>/reload`), and dragging a `.msapp` or an export `.zip` onto the page opens it too (`POST /app/upload`, cache by hash); with `<app>`, it is opened at startup. One UI per WebSocket (`/ws/<id>`), the app's media on `GET /media/<id>/<name>` (`--env`, `--dataverse`, `--libraries` as for `test`, for any open app; `--front-port <n>`: development front end allowed as origin) |
| `node dev.mjs [<app>]` | dev helper: the engine (`dev`, hot reload via `dotnet watch`) and the hot-reloaded front end (Vite, 5173, proxy to 5180), stopped together; prerequisite: Node.js |
| `node publish.mjs [--no-front]` | release: builds the front end (dependencies installed by `npm ci` if missing) then publishes the standalone binary that embeds it, always up to date; `--no-front`: publishes without front end (no npm); the other arguments go to `dotnet publish` (`-r <rid>`…) |
| `cd frontend/react && npm run dev` | front end development alone: Vite server on `http://localhost:5173`, hot reload, `/ws` proxy to the dev runtime, to run with `--front-port 5173` (`VITE_WS_URL` for another URL); prerequisite: Node.js |
| `dotnet test engine` | host tests (network data, dev runtime, CLI) — the engine's suites live with the library |
| `dotnet publish engine/src -c Release` | standalone `pp-canvas-runtime` binary without SDK: single file, self-contained, compressed, partial trimming (framework trimmed), embedded symbols (~20 MB on win-x64, ~22 MB on linux-x64; unsigned: on Windows, the first launch waits for the antivirus scan), in `engine/src/bin/Release/net10.0/<rid>/publish/` (the machine's RID, `-r <rid>` for another target); same commands: `pp-canvas-runtime test <app>`. Embeds the existing `dist` (`-p:IncludeFrontend=false` to exclude it); `node publish.mjs` guarantees it is up to date |
| `npm test` (in `frontend/react`) | front end tests ([details](docs/en/frontend/testing.md)) |

## Architecture

```
  app sources                           data
  Src/*.pa.yaml, .msapr, libraries    memory, Dataverse/Dataworld, connectors
                │                               │
                ▼                               ▼
    ┌──────────────────────────────────────────────────────────┐
    │   Pp.Canvas engine (package): load → type → evaluate      │
    └───────────┬───────────────────────────┬──────────────────┘
                `test`                      `dev`
                │                           │
                ▼                           ▼
   the app's Test Studio tests:   the app in a browser
   results in the console         (React front end, via WebSocket)
   (+ JUnit report for CI)
```

| Folder | Role |
|---|---|
| `engine/` | C# host (.NET 10) and `pp-canvas-runtime` CLI: `Program` (test, dev), `Apps` (loading), `Data` (Dataverse and tabular stores, connectors, tokens), `Hosting` (dev runtime), `Testing` (JUnit report). The engine comes from the `Pp.Canvas` package, which also delivers the control catalog ([origin and fate](docs/en/dependencies.md#the-catalog-comes-from-the-package)) |
| `frontend/` | React front end (Vite, Fluent UI v9), built separately, plugged into the dev runtime ([protocol](docs/en/protocol.md)) |
| `docs/` | documentation of the host and the front end: `fr/` (reference), `en/` (translation) |

Principles: the host assumes nothing about the app and the engine assumes no host — everything in or out goes through the library's ports (`RunContext`, `ITableStore`, `IConnectorService`, `IChoiceValues`), which `engine/` plugs onto the network and the files. Engine details: [library docs](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/); host details: [docs/en/dependencies.md](docs/en/dependencies.md).

## Documentation

| Page | Content |
|---|---|
| [docs/en/hosting.md](docs/en/hosting.md) | dev runtime: host HTTP, WebSocket, served front end |
| [docs/en/protocol.md](docs/en/protocol.md) | messages between the dev runtime and the front end |
| [docs/en/frontend.md](docs/en/frontend.md) | front end architecture, one file per module |
| [docs/en/data.md](docs/en/data.md) | Dataverse, tabular connectors, live mode, tokens |
| [docs/en/testing.md](docs/en/testing.md) | `test` CLI, JUnit report, language, host tests |
| [docs/en/support.md](docs/en/support.md) | what is rendered, rendering limits |
| [docs/en/dependencies.md](docs/en/dependencies.md) | host dependencies: packages, feed, pp-toolkit, Microsoft services, front end |
| [docs/en/references.md](docs/en/references.md) | external sources: Power Fx at Microsoft, observed player, Fluent UI, pp-toolkit |
| [ROADMAP.md](ROADMAP.md) | what comes next (in French) |
| [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/) | the engine: model, loading, typing, runtime, controls, tables, delegation, Test Studio, parity |

## Main limits

- An app opens unpacked, as a `.msapp` directly, as an export folder or in its `.zip`; the archive carries neither `tests/` nor `libraries/` (test data and libraries must come alongside, `--libraries`).
- Partial rendering: about thirty classic controls (containers, galleries, forms and data tables included) and the modern controls (Fluent v9), with the app theme; a type without a view keeps its footprint, dashed. Rendered controls and gaps with the player: [docs/en/support.md](docs/en/support.md); still to render: [ROADMAP](ROADMAP.md#frontend-à-rendre).
- Connector operations with a binary body: not supported.
- Library components: definitions read from their sources, not from the copy published in the `.msapr`; library not found: opaque instance.
- The Power Fx 1.8.1 engine differs from Studio in a few cases (e.g. `Patch` of a row not found succeeds without writing anything).
- Live, the data is not reset between cases; in CI, an application user has no OAuth connection for action connectors.

Full list, by topic: [library support page](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md) (engine) and [docs/en/support.md](docs/en/support.md) (rendering).

## Origin

The engine was extracted from this repository into [pp-canvas](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas) and published as packages (`Pp.Canvas`, `Pp.Canvas.Fixtures`); it itself came from pp-toolkit's test runtime ([provenance and couplings](docs/en/dependencies.md#pp-toolkit)). The two projects evolve separately.
