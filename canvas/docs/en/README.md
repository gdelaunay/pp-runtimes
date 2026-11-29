# Canvas runtime documentation

The engine (loading, typing, evaluation, Test Studio) lives in the [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas): its documentation is in [its repository](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/). What follows documents the host: the CLI, the dev server, the network data, and the front end.

| Page | For |
|---|---|
| [hosting](hosting.md) | understanding and changing the dev runtime (HTTP, WebSocket, served front end) |
| [protocol](protocol.md) | messages between the dev runtime and a front end: fields, keys, JSON values |
| [frontend](frontend.md) | understanding and changing the front end (one file per module in `frontend/`) |
| [data](data.md) | the sources the host plugs in: Dataverse, tabular connectors, live |
| [testing](testing.md) | the `test` CLI, the JUnit report, language, host tests |
| [support](support.md) | what is rendered in the browser, and the rendering limits |
| [dependencies](dependencies.md) | everything the host depends on: packages, resources, pp-toolkit, Dataworld, Microsoft services, front end |
| [references](references.md) | external sources: Power Fx at Microsoft, observed player, Fluent UI, Power Fx in the browser |

Overview and quickstart: [README](../../README.en.md). What comes next: [ROADMAP](../../ROADMAP.md) (in French).

## Rules

These rules apply to all the project documentation (`README`, `ROADMAP`, `docs/`). The French pages (`docs/fr/`) are the reference; `docs/en/` is their translation, updated with them.

**One fact, one home.** Each fact is written once, in the page responsible for it; elsewhere, a link.

| Fact | Home |
|---|---|
| engine behavior, parity limit of a formula or a control, player observation | [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/support.md) |
| inner workings of a library module | [`Pp.Canvas` library, docs](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/) |
| behavior reproduced **on screen**, rendering limit | [support](support.md) |
| inner workings of the host (CLI, dev server, network data) | [hosting](hosting.md), [data](data.md), [testing](testing.md) |
| inner workings of the front end | [frontend](frontend.md) and its pages |
| what goes over the wire between the runtime and a UI | [protocol](protocol.md) |
| coupling to a package, a format, a service, a tool | [dependencies](dependencies.md) |
| what remains to be done, and why | [ROADMAP](../../ROADMAP.md) |

An engine fact is not rewritten here: it is named (`RunContext.MediaUrl`, `ITableStore`, `Patch`…) and linked to the relevant library page when the reader needs the detail. A link into the library's docs gives the page, never a section: its anchors move with it.

**Format of a module page**: the role at the top, followed by `[Back]` to the page that indexes it; **Files** (except when the module fits in a single file, already named at the top); one section per topic; **Extending** at the end of the page.

**Content**: the current state, not the history or the account of the work. A player observation is evidence: its verdict and its ground are recorded in the page responsible for it ([support](support.md) for rendering), not the course of the measurement.
