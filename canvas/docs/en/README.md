# Canvas runtime documentation

| Page | For |
|---|---|
| [tests](tests.md) | writing and running an app's tests |
| [support](support.md) | knowing what is reproduced and rendered, and the limits |
| [engine](engine.md) | understanding and changing the engine (one file per module in `engine/`) |
| [frontend](frontend.md) | understanding and changing the front end (one file per module in `frontend/`) |
| [protocol](protocol.md) | messages between the dev runtime and a front end: fields, keys, JSON values |
| [dependencies](dependencies.md) | everything the engine depends on: packages, embedded resources, pp-toolkit, Dataworld, Microsoft services, front end |
| [references](references.md) | external sources: Power Fx at Microsoft, observed player, Fluent UI, Power Fx in the browser |
| [Fluent theme computation](fluent-theme-calcul.md) | the Fluent UI v9 Theme Designer computation that the engine ports, checked against the player |

Overview and quickstart: [README](../../README.en.md). What comes next: [ROADMAP](../../ROADMAP.md) (in French).

## Rules

These rules apply to all the project documentation (`README`, `ROADMAP`, `docs/`). The French pages (`docs/fr/`) are the reference; `docs/en/` is their translation, updated with them.

**One fact, one home.** Each fact is written once, in the page responsible for it; elsewhere, a link.

| Fact | Home |
|---|---|
| reproduced behavior, parity limit, player observation | [support](support.md) |
| inner workings of an engine module | [engine](engine.md) and its pages |
| inner workings of the front end | [frontend](frontend.md) and its pages |
| what goes over the wire between the runtime and a UI | [protocol](protocol.md) |
| coupling to a package, a format, a service, a tool | [dependencies](dependencies.md) |
| what remains to be done, and why | [ROADMAP](../../ROADMAP.md) |

**Format of a module page** (`engine/`, `frontend/`): the role at the top, followed by `[Back]` to the page that indexes it; **Files** (except when the module fits in a single file, already named at the top); one section per topic; **Extending** at the end of the page.

**Content**: the current state, not the history or the account of the work. A player observation is evidence: its verdict and its ground are recorded in [support](support.md) (method: [references](references.md#method-for-a-player-observation)), not the course of the measurement.
