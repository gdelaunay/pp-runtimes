# Writing an app's tests

The tests are those of **Test Studio** (suites, cases, steps in Power Fx), run locally. [Back](README.md)

## Structure

An app = a `Src/*.pa.yaml` folder (Studio sources), with optionally its `*.msapr` (data sources, connectors) and a `tests/` folder:

| File | Content |
|---|---|
| `tests/*.yaml` | one suite per file |
| `tests/_app.yaml` | global properties: `OnTestCaseStart`, `OnTestCaseComplete`, `OnTestSuiteComplete` |
| `tests/_runtime.yaml` | local execution: `User` (`FullName`, `Email`, `Image`, `EntraObjectId`), `Params` (values of `Param(name)`) |
| `tests/data/*.yaml`, `*.csv` | table rows at the start of each case; without a file, empty tables |
| `tests/connectors/*.yaml` | mocked connector responses; without a file, every call is an error |

Files starting with `_` in `data/` and `connectors/` are ignored.

An app in a pp-toolkit project has its library components in `<app>/../../libraries/<Lib>/Src/Components/*.pa.yaml`, read like local components; other location: `--libraries <folder>`. Library not found: its instances are not typed ([support](support.md#components)).

## Suites and cases

```yaml
Suite: Projects
Description: …          # optional
Id: projects            # optional, the name by default
Cases:
  - Name: Creation
    Steps:
      - Select(btnNew)
      - Description: Name input
        Formula: SetProperty(txtName.Text, "Alpha")
      - Assert(lblTitle.Text = "Alpha", "Expected title")
```

- Step: formula alone, or `{ Description, Formula }`. A formula containing `:` is quoted or put in a `|-` block.
- Each case starts from a fresh app: `OnStart`, start screen, empty variables and collections, tables reloaded, no input, clock at 0.
- A case stops at the first error or the first false `Assert`. A case without steps is skipped.
- `OnTestCaseComplete` sees `TestCaseResult`, `OnTestSuiteComplete` sees `TestSuiteResult` (fields from the Microsoft docs). An error in `OnTestCaseComplete` fails the case, one in `OnTestSuiteComplete` is reported on the suite.

## Test data

One file per table (YAML or CSV), for Dataverse tables and tabular connector tables (SharePoint, SQL Server, Excel).

```yaml
# tests/data/projects.yaml
Table: Projets pp        # optional, the file name by default
Records:
  - Id: 7c1d…            # optional: primary key, generated otherwise
    pptst_nom: Alpha
    pptst_statut: En cours
    pptst_client: Contoso   # lookup: GUID, primary name or { column: value }
```

- **Table**: name in the app, logical name or entity set.
- **Column**: name in the formulas, logical name, display name, or logical name without publisher prefix (`Code` → `pptst_code`).
- **Values**: choice by label or value (Yes/No: also `true` / `false`); multiple choice as a list (CSV: `A;C`); date and time without time zone as is.
- **Lookup**: the target row must be in the test data.
- **SharePoint list**: columns by internal name (`field_2`) or display name; `ID` key (number; otherwise, next after the largest); record column (choice, person) by its value (`cr96f_moteur: Diesel`, `Value` field) or `{ field: value }`.
- **CSV**: separator `,` or `;` (detected), UTF-8; empty cell: column absent; `null`: blank.
- Image, file and untyped columns: not supported.
- All data errors are raised before execution, with file and line.

## Mocked connector responses

One file per connector, checked against its description in the `.msapr` (operations, parameters, response types). Each operation has a case or a list of cases: the first whose `Args` match the arguments passed (without `Args`: any call) gives its response (`Response`, absent: empty response) or an error (`Error`). A call with no case is an error, with its arguments.

```yaml
# tests/connectors/Office365Users.yaml
Connector: office365users          # name in the app, or of the API; default: file name
Operations:
  MyProfileV2:
    Response: { displayName: Alice Martin, mail: alice@contoso.com }
  UserProfileV2:
    - Args: { id: bob@contoso.com }
      Response: { displayName: Bob Durand }
    - Error: User not found
```

## Running

```
dotnet run --project engine/src -- test <app folder> [--junit <file>] [--env <url> | --dataverse <url>] [--libraries <folder>]
```

| Option | Effect |
|---|---|
| `--junit <file>` | writes a JUnit report |
| `--env <url>` | full live mode (below) |
| `--dataverse <url>` | only the Dataverse tables read and written at this address (environment, or Dataworld locally); tabular tables in memory, connectors mocked |
| `--libraries <folder>` | component libraries read from this folder, instead of `<app folder>/../../libraries` |

Exit code: 0 all passed; 1 a case fails; 2 the app or its tests do not load (invalid YAML, test data or mocked responses that do not match the app: file and line or operation given), or JUnit report not written.

Messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language.

### Live mode (`--env https://<org>.crm.dynamics.com`)

> **Opening an app means running its code with your rights.** In live mode (`--env`, `--dataverse`), any app opened by the process — including a `.msapp` dropped on the `dev` page — reads and writes in the environment from its `OnStart`, without the consent Power Apps asks for. Only open trusted apps there; the command announces it at startup ("live mode: real writes to …").

- The app's Dataverse tables read in the environment (Web API); tabular connector tables through the connector service, with the app's connection (reference in the `.msapr`) if it is active, otherwise the API's first active one. Instead of the test data, for each case (the app's data row limit at most without delegation).
- Writes made in the source (`Patch`, `Collect`, `Remove`, `Relate`…). The data is **not** reset between cases: the tests create their own rows and delete them.
- Refused write: `ErrorKind.Sync` error with the server message, in `Errors`.
- Connectors called instead of the mocked responses, with an active connection of the environment, like Power Apps.
- Authentication: `az` session in development; in CI, application user (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`, as with `DefaultAzureCredential`).

### JUnit report

One Test Studio suite per `<testsuite>`, one case per `<testcase>` (`classname`: the suite, `time`: duration), `<failure>` (step and message), `<skipped>` (skipped case). The case's traces (`Trace`), notifications (`Notify`) and `Launch` in `<system-out>`. `OnTestSuiteComplete` failure: case `OnTestSuiteComplete` as `<error>`. The file's folder is created if needed; no report if the app does not load.
