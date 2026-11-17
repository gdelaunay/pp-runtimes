# Tests and CLI

Reading an app's `tests/`, running the Test Studio suites, report, CLI. Then the tests of the engine itself. [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Program.cs` | `pp-canvas test` CLI |
| `Testing/TestLoader.cs` | `tests/*.yaml`, `_app.yaml`, `_runtime.yaml` → `AppTests` |
| `Testing/TestData.cs` | `tests/data/*` → rows per table |
| `Testing/ConnectorData.cs` | `tests/connectors/*.yaml` → `SimulatedConnectors` |
| `Testing/TestRunner.cs` | running suites and cases |
| `Testing/JUnitReport.cs` | JUnit report |

## CLI (`Program.cs`)

`pp-canvas test <folder> [--junit <file>] [--env <url> | --dataverse <url>] [--libraries <folder>]` — the `dev` command of the same `Program.cs`: [hosting](hosting.md). `--env` and `--dataverse`: exclusive (code 2).

1. `AppLoader.Load`, `TestLoader.Load`.
2. `--dataverse`: `Dataverse` alone. `RunContext.Store` returns the Dataverse table, `null` for a `Tabular` source (stays in memory); mocked connectors. Local address: without token (Dataworld, `database/`).
3. `--env`: `DefaultAzureCredential`, `Dataverse`, then `Connections` if the app has connectors or tabular tables. `RunContext.Store`: `TabularStore` for a `Tabular` source, otherwise `dataverse.Store`; `RunContext.Connectors`: `ConnectorClient`.
4. `TestRunner.RunAsync`, `JUnitReport.Write` if `--junit`.
5. Console output: one line per case (✓, ✗ with step and message, `-` skipped), then totals.

Exit code: 0 all passed; 1 a case or `OnTestSuiteComplete` failed; 2 usage, loading or report writing (`IOException`, `InvalidDataException`, access, HTTP, authentication).

Message language: `PP_LANG` (`fr`, `en`), otherwise the system's; English if it is not French ([conventions](../engine.md#conventions)).

## AppTests

`AppTests(Properties, Suites, Context)`: `Properties` = `_app.yaml` (`OnTestCaseStart`, `OnTestCaseComplete`, `OnTestSuiteComplete`); `Suites`: `TestSuite(Id, Name, Description, Cases)`; `TestCase(Id, Name, Description, Steps)`; `TestStep(Description, Formula)`; `Context`: `RunContext` ([runtime](runtime.md#runcontext)).

`TestLoader.Load`: without a `tests/` folder: empty suites. One suite per `*.yaml` (except `_app` and `_runtime`), `Suite` key required; `Id` the name by default. Step: formula alone, or `{ Description, Formula }`. `_runtime.yaml`: keys `User` (`FullName`, `Email`, `Image`, `EntraObjectId`) and `Params`, simple values; unknown key: error. Data: `TestData.Load` and `ConnectorData.Load`.

## Test data

`TestData.Load(appDir, data)`: `tests/data/*.yaml|yml|csv` (`_…` files ignored), one file per table.

- **Table**: `Table` key of the YAML, otherwise file name; name, logical name or entity set, case ignored.
- **Column**: name in the formulas, logical name, display name, or logical name without publisher prefix (`Code` → `pptst_code`) (`FindColumn`).
- **YAML**: `Table` (optional), `Records`; `Id` sets the key (Dataverse GUID, number for a list); `ManyToMany`: the N-N associations, per relationship (`{ relationship: [rows] }`).
- **CSV**: separator `,` or `;` (detected on the header), quotes, UTF-8 with or without BOM; empty cell: column absent; `null`: blank.
- **Conversion** (`Convert`, `Option`, `Fields`) according to `Column.Type`: choice by label or value (Yes/No: also `true` / `false`), multiple choice as a list (CSV: `A;C`), date and time without time zone as is, record column by `Value` alone or `{ field: value }`, table column as a list of records.
- **Lookups**: resolved once all rows are read: GUID, value of the primary name, or `{ column: value }`; the target must be in the data (a single row).
- **N-N associations** (`ManyToMany`): also resolved after reading all rows. The relationship is designated by the name of the relationship column (navigation / schema / intersect, with or without prefix) or by the logical name of the table on the other side (if there is only one relationship to it, otherwise: ambiguity); the associated rows are designated like a lookup. Each resolved association becomes a `SeedAssociation` (intersect table, canonical pair Entity1 / Entity2), returned by the overload `Load(appDir, data, out associations)` and taken by `TestLoader` into `RunContext.Associations` (filling the in-memory tracking at `Reset`).
- **Key**: generated if absent (GUID; list: next number after the largest, in file order).
- All errors are raised together: `Invalid test data:` + one line per error (file, line, column).

## Mocked responses

`ConnectorData.Load(appDir, data)`: `tests/connectors/*.yaml` (`_…` files ignored), one file per connector: `Connector` (name in the app or of the API, default: file name), `Operations`: an operation = a case or a list of cases `{ Args?, Response?, Error? }`. Checked against the app's WADL: operation, parameters of `Args`, `Response` converted (`Json`) to the response type (text, number, boolean, date, record, table; untyped object: guessed values). Errors raised together.

## TestRunner

`new TestRunner(app, tests, verify?)`: `Runtime(app, scripts, context)` where `scripts` = step formulas + properties of `_app.yaml` (they take part in the inference: `Set` in a step). `Locals`: `OnTestCaseComplete` sees `TestCaseResult`, `OnTestSuiteComplete` sees `TestSuiteResult` (fields from the Microsoft docs). `verify`: `Runtime.Verify` ([runtime](runtime.md#reactivity)), differences in `Inconsistencies`.

**`RunCaseAsync`**:

1. `Runtime.Reset()`.
2. Case without steps: `Skipped`.
3. `StartAsync` (failure: `app start: …`), `OnTestCaseStart`, then each step; after each, `AdvanceTimersAsync`. Stop at the first error or the first false `Assert` (`Failure`); `failedStep` = number (1-based).
4. `OnTestCaseComplete` with `TestCaseResult`; its error fails a case that had passed.
5. `CaseReport(Id, Name, Status, Step, Message, Duration, Traces, Notifications, Launches)`.

**`RunAsync`**: suites in order, then `OnTestSuiteComplete` (error: `SuiteReport.Error`).

## JUnitReport

`Write(suites, path)` (folder created) / `Build`. One `<testsuite>` per suite, one `<testcase>` per case (`classname` = suite), `<failure>` (step and message), `<skipped>`, `<system-out>` (`Trace :`, `Notify :`, `Launch :`). `OnTestSuiteComplete` failure: case `OnTestSuiteComplete` as `<error>`. Characters forbidden in XML 1.0 removed.

## Engine tests

`engine/tests/` (xUnit, `PpCanvas.Tests`), messages in French whatever the machine's language (`I18nTests`). Test apps: `fixtures/apps/` (`Fixtures.Load`, `Fixtures.Dir`); component libraries: `fixtures/libraries/` (`<appDir>/../../libraries` from a test app). `fixtures/apps/` holds 12 unpacked apps, a lone `.msapp` (`Packaged/Runtime.msapp`), a classic export folder (`Exportee`) and its `.zip` (`Exportee.zip`).

| App | Origin / content |
|---|---|
| `Runtime` | written for the engine: input, collections, navigation, context, galleries, forms, choice lists, components, timers, canvas functions; its `Accueil.OnVisible` runs `SetFocus(txtNom)`, which exercises the batch's `focus` field |
| `Donnees` | Dataverse tables and test data, writes, `Errors`, `Defaults`, `DataSourceInfo`, `Validate` |
| `TestStudio` | multiple suites, `_app.yaml` |
| `Dataverse` | tables and choices, component from a library absent from the fixtures (opaque instance) |
| `N2N` | real N-N relationship Essais pp ↔ Contacts: loading of both sides, test data with `ManyToMany`, in-memory suite (linked read, `Relate` / `Unrelate`, row not found, association already present or absent) |
| `Connecteurs` | Office 365 Users, mocked responses |
| `ConnecteurPerso` | custom connector, mocked responses |
| `SharePoint` | SharePoint list, test data |
| `Tabulaire` | SQL Server, Excel, SharePoint list (multiple choices and persons, lookup) |
| `Themes` | modern themes: the entries of `References/ModernThemes.json` observed on seven app exports (lock, extreme torsion and vibrancy, adjusted shade, `RedTheme`), a screen whose controls render the catalog defaults citing `App.Theme` ([computation](../fluent-theme-calcul.md#observation-apps)) |
| `Reactive` | Responsive layout (`DocumentLayoutScaleToFit` false): `App.Width/Height` follow the size reported by the host |
| `Carre` | square Fixed layout (800 × 800): `Screen.Orientation` and `Screen.Size` at the tie of two breakpoints |
| `Packaged`, `Exportee`, `Exportee.zip` | the three packaged app shapes: lone `.msapp` (archive of `Runtime`), export folder and its `.zip` — none carries `tests/` or `libraries/` |

| Test file | Covers |
|---|---|
| `TestStudioTests` | expected status of each case of the apps; cached values checked throughout (`CacheMatchesFullEvaluation`) |
| `RecalcTests` | values sent to the listening UI, cost of an action in evaluations, target chosen by `SetFocus` (reachable classic control, last call wins, gallery and `-1` and other screen: no batch), effects on the browser (`Launch` URL, order, batch of the action), `SaveData` data kept by the browser and reread at the collection's type |
| `DevSessionTests` | dev runtime messages: startup screen (with `focus`), input, click, unknown target, media; sessions sharing an app's types, not its state |
| `WebAssetsTests` | embedded front end served by the dev runtime (`Hosting/WebAssets`): `index.html` (HTML carrying `id="root"`), content type of a resource, `licenses.md`, unknown path and traversal outside the table — skipped if `dist` is not embedded (`WebFact` cases) |
| `LoaderTests` | elements, tables, choices, loading errors |
| `MsappTests` | the packaged shapes: `.msapp` read as is, export folder, `.zip`, refusals (archive without `Src`, invalid YAML, `.zip` depending on its content) |
| `AppRegistryTests` | opening an app by its path (id, single loading, reloading, closing) and folder browser (`Folders`) |
| `UploadTests` | drop of a `.msapp`: same bytes → same app, invalid bytes refused |
| `TypingTests` | formulas refused at typing |
| `TestDataTests` | test data, errors |
| `ConnectorTests` | mocked connectors; `Live*` live (read only) |
| `DataverseTests` | live tables: read, writes (including lookup cleared on a row recreated by the upsert), refusals, same queries as memory, image column (`SourceImage`: Dataverse only, not applicable on Dataworld) |
| `DataverseStoreTests` | write requests on a fake server: lookup cleared in a single `PATCH` (`_<lookup>_value: null`, `AutoDisassociate`), lookup set by `@odata.bind` |
| `ManyToManyTests` | N-N outside execution: columns set on both sides, typing (table on the other side), test data associations, shared in-memory tracking |
| `DataverseN2NTests` | live N-N (Dataworld): read by navigation from both sides, `Relate` / `Unrelate`, duplicate and absent without error, row not found |
| `SharePointTests` | list; live: `DelegationMatchesMemory`, `MissingRowWrites` (`Patch` and `Remove` of a row deleted meanwhile) |
| `TabularTests` | SQL Server, Excel, live array columns |
| `DelegationTests` | 600 rows in memory: delegated filter, search, sort, count, aggregates, the rest capped |
| `NotificationTests` | notification of a failed write |
| `ThemeTests` | ramp of each theme against the player observations, `PrimaryForeground`, settings read from the archive, themes as globals, published values and publication when the active theme changes |
| `JUnitReportTests` | report |
| `I18nTests` | message language: French reference, English from the catalog, fallback to French, engine and Power Fx messages in the session language, browser language (`Accept-Language`) |

**Live tests**: `LiveFact(variable)` attribute, skipped if the variable is absent. Paths from the repository root.

| Variable | Suite | Required environment |
|---|---|---|
| `PP_CANVAS_ENV` | `DataverseTests` | tables of `Donnees` (solution `pptst_`) and row `DATA-001`: `dataworld serve canvas/engine/tests/fixtures/apps/Donnees/Donnees.msapr --db :memory: --data database/tests/fixtures/data` |
| `PP_CANVAS_ENV` | `DataverseN2NTests` | N-N link of `N2N` and its seed (essai `E1` ↔ contact `Anne`): `dataworld serve canvas/engine/tests/fixtures/apps/N2N/N2N.msapr --db :memory: --data canvas/engine/tests/fixtures/apps/N2N/tests/data` |
| `PP_CANVAS_CONNECTORS_ENV` | `ConnectorTests`, `SharePointTests`, `TabularTests` | active connections Office 365 Users and PP Runtime Test API (solution `PPRuntimeTests`); list `test_transformation_Voitures` (SharePoint); connections of the `Tabulaire` app (SQL Server, Excel) |
| `PP_CANVAS_SHAREPOINT_SITE`, `PP_CANVAS_SQL_SERVER` | `SharePointTests`, `TabularTests` | anonymized fixtures (`contoso`): real URL of the SharePoint site and real host of the SQL server, put back into the sources' dataset (`LiveSource`) |

The live tests compare the rows and aggregates of the real source with those of the `MemoryStore`: they guarantee that the in-memory semantics stay the source's.

`PP_CANVAS_ENV` only carries one URL for two suites targeting two apps: `serve` accepts several `.msapr` (the schemas merge), but the initial data only loads once, from a single `--data`, and the two seeds do not live in the same place. The suites are therefore run one after the other, each on its own instance (`dotnet test engine --filter FullyQualifiedName~DataverseN2NTests`).

## Extending

- New file or key in `tests/`: `TestLoader` (suites, `_runtime`), `TestData` (data), `ConnectorData` (responses).
- New report field: `CaseReport`, `Program` (console), `JUnitReport`.
- New tested behavior: a Test Studio case in an app of `fixtures/apps` + its expected status in `TestStudioTests`; new app = new folder + row above; new library component = `fixtures/libraries/<Lib>/Src/Components/`.
