<div align="center">

<img src="assets/canvas.svg" alt="Canvas" width="72" height="72" />
<img src="assets/dataworld.svg" alt="Dataworld" width="72" height="72" />
<img src="assets/flow.svg" alt="Flow, upcoming" width="72" height="72" />

# pp-runtimes

**Run and test a Power Apps canvas app on your machine or in CI, without any Microsoft service.**

[![CI](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/ci.yml/badge.svg)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions)
[![.NET](https://img.shields.io/badge/.NET-10-512bd4)](https://dotnet.microsoft.com)
[![Power Fx](https://img.shields.io/badge/Power%20Fx-1.8.1-742774)](https://learn.microsoft.com/en-us/power-platform/power-fx/overview)

[**Français**](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/README.md) · [**Canvas documentation**](canvas/docs/en/README.md) · [**Dataworld documentation**](database/docs/en/database.md) · [**Third-party notices**](THIRD-PARTY-NOTICES.md)

</div>

---

The canvas runtime opens an exported app (`.msapp` or `.msapr`) and renders it in a browser: formulas evaluated in Power Fx, typed by inference the way Studio does it, screen by screen. The player's behaviors were documented by observation and reproduced faithfully, down to messages and pixels. Its Test Studio tests run headless against the same engine.

| Part | Role |
|---|---|
| <img src="assets/canvas.svg" width="28" align="absmiddle" alt="" /> [canvas/](canvas/README.en.md) | canvas app runtime: loads an exported app, types its formulas like Studio, runs its Test Studio tests, displays it in a browser |
| <img src="assets/dataworld.svg" width="28" align="absmiddle" alt="" /> [database/](database/README.en.md) | Dataworld: local service that answers like the Dataverse Web API, on SQLite, from an app's `.msapr` |
| <img src="assets/flow.svg" width="28" align="absmiddle" alt="" /> *flow* | local runtime for flows — not created in this repository yet |

The parts are independent: the canvas runtime talks to Dataworld as it would to a Dataverse environment, over HTTP. A shared canvas core (model, typing, evaluation) is to be extracted from it, to serve a pp-studio as well.

## Getting started

Prerequisites: .NET 10 SDK; Node.js for the canvas runtime front end.

```
# canvas runtime front end, built once
cd canvas/frontend/react && npm ci && npm run build

# open an app in a browser (http://localhost:5180)
dotnet run --project canvas/engine/src -- dev path/MyApp

# run its Test Studio tests
dotnet run --project canvas/engine/src -- test path/MyApp

# serve its Dataverse tables (http://localhost:5555)
dotnet run --project database/src -- serve path/MyApp/MyApp.msapr
```

Tests: `dotnet test canvas/engine`, `dotnet test database`, `npm test` in `canvas/frontend/react`.

Messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language; the canvas runtime page follows the browser's.

## Documentation

| Page | Contents |
|---|---|
| [canvas/docs/en/README.md](canvas/docs/en/README.md) | index of the canvas runtime documentation |
| [canvas/docs/en/engine.md](canvas/docs/en/engine.md) | engine: formulas, reactivity, controls, tests |
| [canvas/docs/en/support.md](canvas/docs/en/support.md) | each control's rendering, documented against the player |
| [database/docs/en/database.md](database/docs/en/database.md) | Dataworld: API, schema, storage |

## Non-affiliation and third-party licenses

Independent project, not affiliated with or endorsed by Microsoft. The Power Apps and Dataverse formats and behaviors it supports were documented by observation (exported files, results in Studio and the player), for interoperability. Microsoft, Power Platform, Power Apps, Power Fx and Dataverse are trademarks of the Microsoft group of companies. Third-party components redistributed: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

None. The project will remain unlicensed until it is split into reusable parts.

## Development

CI: `.github/workflows/`, read by both forges (Forgejo as a fallback, self-hosted Linux and Windows runners; both parts' and the front end's tests, translation coverage; binaries attached to the release on `v*` tags). `scripts/dataworld-tests.sh` runs the canvas runtime's live tests against Dataworld, locally and in CI.
