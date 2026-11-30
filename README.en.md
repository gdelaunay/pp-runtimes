<div align="center">

<img src="assets/canvas.svg" alt="Canvas" width="72" height="72" />
<img src="assets/flow.svg" alt="Flow, upcoming" width="72" height="72" />

# pp-runtimes

**Run and test a Power Apps canvas app on your machine or in CI, without any Microsoft service.**

[![CI](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/ci.yml/badge.svg)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/ci.yml)
[![Release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/release.yml/badge.svg)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/actions/workflows/release.yml)
[![.NET](https://img.shields.io/badge/.NET-10-512bd4)](https://dotnet.microsoft.com)
[![pp-canvas-runtime](https://img.shields.io/badge/pp--canvas-runtime-v0.2.1-C93C71)](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases/latest)
[![Power Fx](https://img.shields.io/badge/Power%20Fx-1.8.1--pp-742774)](https://forgejo.gdelaunay.fr/gdelaunay/pp-power-fx)

[**Français**](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/README.md) · [**Canvas documentation**](canvas/docs/en/README.md) · [**Canvas binary**](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) · [**Third-party notices**](THIRD-PARTY-NOTICES.md)

</div>

---

<img src="assets/canvas-runtime.png" alt="The canvas runtime: a Power Apps canvas app rendered in the browser, screen list on the left, subframe settings on the right" />

The canvas runtime opens an exported app (`.msapp` or `.msapr`) and renders it in a browser: formulas evaluated in Power Fx, typed by inference the way Studio does it, screen by screen. The player's behaviors were documented by observation and reproduced faithfully, down to messages and pixels. Its Test Studio tests run headless against the same engine.

| Part | Role |
|---|---|
| <img src="assets/canvas.svg" width="28" align="absmiddle" alt="" /> [canvas/](canvas/README.en.md) | canvas app runtime: loads an exported app, types its formulas like Studio, runs its Test Studio tests, displays it in a browser |
| <img src="assets/flow.svg" width="28" align="absmiddle" alt="" /> *flow* | local runtime for flows — not created in this repository yet |

The parts are independent: the canvas runtime talks to Dataworld (a separate repository) as it would to a Dataverse environment, over HTTP. The shared canvas core (model, typing, evaluation, Test Studio) has left this repository: it is the [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), published as packages on the [Forgejo feed](https://forgejo.gdelaunay.fr/gdelaunay/-/packages) and consumed here like any package — it will serve a pp-studio as well.

## Getting started

Nothing to install: `pp-canvas-runtime` is a standalone binary, front end embedded, on the [release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) (`win-x64`, `linux-x64`, `osx-arm64`).

```
pp-canvas-runtime                        # alone: dev, the page opens in the browser
pp-canvas-runtime dev path/MyApp       # the page on http://localhost:5180
pp-canvas-runtime test path/MyApp      # the app's Test Studio suites
```

Dataworld, the local data service, is a .NET tool (`Pp.Dataworld`) installed from the Forgejo feed: see [its repository](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld).

From the repository (prerequisites: .NET 10 SDK and access to the [Forgejo feed](https://forgejo.gdelaunay.fr/gdelaunay/-/packages) — the engine comes from the `Pp.Canvas` package; Node.js for the canvas runtime front end):

```
# canvas runtime front end, built once
cd canvas/frontend/react && npm ci && npm run build

# open an app in a browser (http://localhost:5180)
dotnet run --project canvas/engine/src -- dev path/MyApp

# run its Test Studio tests
dotnet run --project canvas/engine/src -- test path/MyApp
```

Tests: `dotnet test canvas/engine` (the host — the engine's suites live with the library), `npm test` in `canvas/frontend/react`.

Messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language; the canvas runtime page follows the browser's.

## Documentation

| Page | Contents |
|---|---|
| [canvas/docs/en/README.md](canvas/docs/en/README.md) | index of the canvas runtime documentation |
| [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/) | engine: formulas, reactivity, controls, tables, Test Studio, parity |
| [canvas/docs/en/support.md](canvas/docs/en/support.md) | each control's rendering, documented against the player |

## Third-party licenses

Third-party components redistributed: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

None for this repository. The parts that leave it are published under their own license: [MIT](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/LICENSE) for `Pp.Canvas` and the Power Fx fork.

## Development

CI: `.github/workflows/`, read by both forges (Forgejo as a fallback, self-hosted Linux and Windows runners; the brick's and the front end's tests, translation coverage).

Release (`release.yml`, on a `v*` tag): the tag must carry the version of `canvas/engine/src/PpCanvas.csproj`, the suites run again, then three standalone `pp-canvas-runtime` binaries (win-x64, linux-x64, osx-arm64) with the embedded front end are attached to the [release](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/releases) along with the third-party notices — the mirror picks them up on GitHub. The `pp-canvas-runtime` badge at the top of the page follows the tag. Only the canvas brick is released, and this repository publishes nothing on NuGet — `Pp.Canvas` and `Pp.Canvas.Fixtures` come from [the library's repository](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas), consumed here at pinned versions.

---

<sub>Independent project, not affiliated with or endorsed by Microsoft. The Power Apps and Dataverse formats and behaviors it supports were documented by observation (exported files, results in Studio and the player), for interoperability. Microsoft, Power Platform, Power Apps, Power Fx and Dataverse are trademarks of the Microsoft group of companies.</sub>
