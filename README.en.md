# pp-runtimes

[Français](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/README.md)

Local runtimes for Power Platform: run and test a Power Apps canvas app on your machine or in CI, without any Microsoft service.

| Part | Role |
|---|---|
| [canvas/](canvas/README.en.md) | canvas app runtime: loads an exported app, types its formulas like Studio, runs its Test Studio tests, displays it in a browser |
| [database/](database/README.en.md) | Dataworld: local service that answers like the Dataverse Web API, on SQLite, from an app's `.msapr` |

The two parts are independent: the canvas runtime talks to Dataworld as it would to a Dataverse environment, over HTTP.

Independent project, not affiliated with or endorsed by Microsoft. The Power Apps and Dataverse formats and behaviors it supports were documented by observation (exported files, results in Studio and the player), for interoperability. Microsoft, Power Platform, Power Apps, Power Fx and Dataverse are trademarks of the Microsoft group of companies.

## Getting started

Prerequisites: .NET 10 SDK; Node.js for the canvas runtime front end.

```
# canvas runtime front end, to build once
cd canvas/frontend/react && npm ci && npm run build

# open an app in a browser (http://localhost:5180)
dotnet run --project canvas/engine/src -- dev path/MyApp

# run its Test Studio tests
dotnet run --project canvas/engine/src -- test path/MyApp

# serve its Dataverse tables (http://localhost:5555)
dotnet run --project database/src -- serve path/MyApp/MyApp.msapr
```

Tests: `dotnet test canvas/engine`, `dotnet test database`, `npm test` in `canvas/frontend/react`.

Messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language; the canvas runtime page follows the browser language.

## License

To be defined. Redistributed third-party components: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Development

CI: `.github/workflows/`, read by both forges (Forgejo as fallback, self-hosted Linux and Windows runners; tests of both parts and of the front end, translation coverage; binaries attached to the release on `v*` tags). `scripts/dataworld-tests.sh` runs the canvas runtime live tests against Dataworld, locally as in CI.

`_upstream/` (ignored by Git): reference clones, to be made by hand: pp-toolkit (Studio observation sheets, including `reference/app-settings.md`), [winjs](https://github.com/winjs/winjs) (behavior of classic controls), [fluentui](https://github.com/microsoft/fluentui) (`@fluentui/react-components` v9), [canvas-app-visualizer](https://github.com/ECas95/canvas-app-visualizer) (Blazor WASM + Power Fx static analyzer).
