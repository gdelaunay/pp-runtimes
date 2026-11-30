# CLI and host tests

`pp-canvas-runtime`: the command line that runs an app's Test Studio suites, and the tests of the host code (network data, dev runtime, file drops). The engine, the reading of `tests/` and the execution of the suites come from the [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/testing.md). [Back](README.md)

## Files

| File | Role |
|---|---|
| `Program.cs` | `pp-canvas-runtime test` / `dev` / `--version` CLI |
| `Apps.cs` | a path → the typed app and its tests, context plugged ([data](data.md#plugging-the-ports)) |
| `Testing/JUnitReport.cs` | JUnit report |
| `I18n.cs` | host message catalog, added to the library's |

## CLI

`pp-canvas-runtime test <folder> [--junit <file>] [--env <url> | --dataverse <url>] [--libraries <folder>]` — `dev`: [hosting](hosting.md). `--env` and `--dataverse`: exclusive (code 2).

1. `Apps.LoadAsync`: loading and typing by the library, test data and mocked responses, then the live sources when the option is given.
2. `--dataverse`: a `Dataverse` alone, no token on a local address (Dataworld); the Dataverse tables come from the source, tabular sources stay in memory.
3. `--env`: `DefaultAzureCredential`, tables and tabular sources read, connectors called live ([data](data.md)).
4. `TestRunner.RunAsync`, then `JUnitReport.Write` with `--junit`.
5. Console output: one line per case (✓, ✗ with step and message, `-` skipped), one line per suite, then the totals.

Exit code: 0 all passed; 1 a case or `OnTestSuiteComplete` failed; 2 usage, loading or writing the report (`IOException`, `InvalidDataException`, access, HTTP, authentication, JSON).

In live mode a line warns on `stderr` (`mode direct : écritures réelles sur <url>`): any app opened acts with the user's rights, without a consent prompt.

## JUnit report

`Write(suites, path)` (folder created) / `Build`. One `<testsuite>` per suite, one `<testcase>` per case (`classname` = the suite), `<failure>` (step and message), `<skipped>`, `<system-out>` (`Trace:`, `Notify:`, `Launch:`). `OnTestSuiteComplete` failure: an `OnTestSuiteComplete` case as `<error>`. Characters forbidden in XML 1.0 removed.

## Message language

The mechanism (`T`, cultures, `PP_LANG`) lives in the library: it reads the terminal language at the first message, the host calls nothing. The host adds its own catalog at startup: `I18n.AddCatalog` on its embedded `en.json` (`Program.cs`), which carries the CLI and dev runtime texts — French stays the key, English the translation. `node scripts/i18n-test.mjs` checks that every text of the two bricks (canvas host, front end) is translated; `--write` adds the missing ones as `""`.

## Host tests

`engine/tests/` (xUnit, `PpCanvas.Tests` assembly, `InternalsVisibleTo` of the library), messages in French whatever the machine's language (`I18nTests`). **The test apps are no longer in this repository**: `fixtures/apps` and `fixtures/libraries` come from the `Pp.Canvas.Fixtures` content package, copied to the output folder (`Fixtures.Dir`, `Fixtures.Load`).

| File | Covers |
|---|---|
| `CliTests` | CLI exit codes (usage, loading, version, app without tests) |
| `DevSessionTests` | dev runtime messages: start screen (with `focus`), input, click, unknown target, media; sessions sharing an app's types but not its state |
| `DevServerTests` | origin guard: loopback only, declared development front end admitted |
| `AppRegistryTests` | opening an app by path (id, single load, reload, close), folder browser (`Folders`) |
| `UploadTests` | dropping a `.msapp`: same bytes → same app, invalid bytes refused |
| `WebAssetsTests` | embedded front end served by the dev runtime: `index.html`, resource content type, `licenses.md`, unknown path and traversal out of the table — skipped when `dist` is not embedded (`WebFact`) |
| `FileTests` | an app's dropped files (`AddMedia`, `Attachments`) and the URLs the host gives them |
| `MsappTests` | the CLI's path on a `.msapp` without `tests/`: empty context. Reading the archives is tested in the library |
| `DataverseStoreTests` | Dataverse requests against a fake server: read pages, write forms observed on the player (cleared lookup in a single `PATCH`, `@odata.bind`) |
| `ConnectorTests` | connectors mocked from a fixture's WADL; refusals at typing; `Live*` in the environment (read only) |
| `DataverseTests` | live tables: reads, writes (including a cleared lookup on a row recreated by upsert), refusals, same queries as memory, image column |
| `DataverseN2NTests` | live N-N relations (Dataworld): read by navigation from both sides, `Relate` / `Unrelate`, duplicate and absent without error, missing row |
| `SharePointTests` | list; live: delegation equal to memory, writes on a row deleted in the meantime |
| `TabularTests` | SQL Server, Excel, table columns, live |
| `JUnitReportTests` | report: counts, outcomes, outputs, suite failure, forbidden characters |
| `I18nTests` | French reference of the host texts, browser language (`Accept-Language`) |

**Live tests**: `LiveFact(variable)` attribute, skipped when the variable is absent. They compare the rows and aggregates of the real source with those of the library's in-memory store — which is what keeps the mocked semantics that of the source. They call real services or Dataworld, and are therefore out of CI by default. The `Dataverse*` suites run locally, against a Dataworld instance the developer starts themselves from [pp-dataworld](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld).

| Variable | Suite | Required environment |
|---|---|---|
| `PP_CANVAS_ENV` | `DataverseTests` | the `Donnees` fixture's tables (`pptst_` solution) and row `DATA-001`: `dataworld serve …/fixtures/apps/Donnees/Donnees.msapr --db :memory: --data <pp-dataworld>/tests/fixtures/data` (seed from [the repository](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld)) |
| `PP_CANVAS_ENV` | `DataverseN2NTests` | the `N2N` fixture's N-N report and its seed (trial `E1` ↔ contact `Anne`): `dataworld serve …/fixtures/apps/N2N/N2N.msapr --db :memory: --data …/fixtures/apps/N2N/tests/data` |
| `PP_CANVAS_CONNECTORS_ENV` | `ConnectorTests`, `SharePointTests`, `TabularTests` | active connections Office 365 Users and PP Runtime Test API (`PPRuntimeTests` solution); list `test_transformation_Voitures` (SharePoint); the `Tabulaire` fixture's connections (SQL Server, Excel) |
| `PP_CANVAS_SHAREPOINT_SITE`, `PP_CANVAS_SQL_SERVER` | `SharePointTests`, `TabularTests` | anonymized fixtures (`contoso`): real SharePoint site URL and real SQL host, put back in the sources' data set (`LiveSource`) |

`PP_CANVAS_ENV` carries a single URL for two suites aiming at two apps: `serve` accepts several `.msapr` (schemas merge), but the initial data loads once, from a single `--data`. The suites therefore run one after the other, each on its own instance (`dotnet test canvas/engine --filter FullyQualifiedName~DataverseN2NTests`).

## Extending

- CLI option: `Program.cs` (reading, known options per command); effect on the context: `Apps.LoadAsync` and [data](data.md).
- New report field: `JUnitReport` (the result type comes from the library).
- New host behavior: a test in `engine/tests/`; if it needs an **app**, the fixture changes in the library's repository — here only `Fixtures.cs` (comment) and the row of the table above.
- New translation: `T($"…")` in the code, then `node scripts/i18n-test.mjs --write` and the translation in the brick's `en.json`.
