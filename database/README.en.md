# Dataworld

[Français](https://forgejo.gdelaunay.fr/gdelaunay/pp-runtimes/src/branch/main/database/README.md)

Local service that answers like the **Dataverse Web API** (`/api/data/v9.2/`), on **SQLite**. Give it a canvas app's `.msapr`: it infers the tables from it (columns, choices, relationships) and serves them, without any Microsoft service. For development, preview, CI or offline work.

Working name. Independent project, not affiliated with or endorsed by Microsoft; behaviors documented by observation, for interoperability ([root README](../README.en.md)).

## Quickstart

Prerequisite: .NET 10 SDK.

```
# serve an app's Dataverse tables, with initial data
dotnet run --project database/src -- serve path/app.msapr --data path/data

# run the app's tests against Dataworld (canvas runtime)
dotnet run --project canvas/engine/src -- test path/app --dataverse http://localhost:5555

# manage the data with pp-toolkit (environment http://localhost:5555 in pp.config.json)
pp data push
pp data pull <table>
```

```
curl "http://localhost:5555/api/data/v9.2/pptst_ppprojets?\$select=pptst_nom&\$filter=startswith(pptst_nom,'al')"
```

| `serve` option | Role |
|---|---|
| `<app.msapr \| folder>…` | schema: the apps' Dataverse tables (folder: its `.msapr` files); several apps add up |
| `--db <file>` | SQLite database, kept from one run to the next (default `dataworld.db`; `:memory:`: not kept) |
| `--data <folder>` | initial data in the `pp data` format (YAML, CSV of the maker export), loaded if the database is empty |
| `--port <n>` | default 5555 |

`dataworld --version` prints the version. CLI and loading messages in French or English: `PP_LANG` (`fr`, `en`), otherwise the system language; Web API errors stay in English, like Dataverse's.

## Architecture

```
app.msapr ──┬──> pp-canvas-runtime (typing, formulas) ──HTTP Web API───────┐
            └──> dataworld (schema, SQLite) <──────────────────────────────┘
data/*.yaml|csv ──> dataworld (if database empty)  ·  pp-toolkit (pp data) ──HTTP──> dataworld
```

- **A service, not a library**: as in Power Platform, the database exists independently of the apps. The canvas runtime calls it through its usual Dataverse client; no code reference between the two, only the protocol.
- **Schema taken from the `.msapr`**: it contains the full metadata of each table (Web API `EntityMetadata` format), kept as is in the database.
- **Dataverse semantics**: same rows selected, same sort orders, same refusals. Checked by the runtime's live tests, which pass identically against Dataworld.

| Module (`src/`) | Role |
|---|---|
| `Schema/` | reading the `.msapr`, metadata → schema, merge across apps |
| `Storage/` | SQLite database, value conversions |
| `OData/` | `$filter`, reads, aggregates → SQL |
| `Api/` | Web API routes, writes, metadata (`EntityDefinitions`), solutions and languages, errors |
| `Seed.cs` | initial data |

## Limits

- **Dataverse tables only**: SharePoint lists, SQL Server, Excel and connectors remain mocked by the runtime.
- **Schema fixed by the `.msapr` files**: read-only metadata (no `pp tables push`); tables targeted by a lookup but absent from the apps (`account`, `systemuser`…) unknown: their GUIDs are kept as is, and `pp data pull` drops the lookups that target them.
- Not supported: `$count`, `$expand` other than lookups, alternate keys, views, custom actions and APIs, calculated columns (read empty), images.
- No authentication, no row-level or role security: one fixed user, owner of everything.
- No server-side logic (plug-ins, workflows, business rules): an app that depends on it behaves differently.
- One request at a time: designed for a workstation or CI, not for load.

Dataworld implements an OData interface (open standard); it rehosts neither the Dataverse code nor the Dataverse service.

## Development

```
dotnet test database/Dataworld.slnx
```

Against the runtime: serve `database/tests/fixtures` (`Donnees.msapr`, `data/`), then `PP_CANVAS_ENV=http://localhost:5555 dotnet test canvas/engine/tests --filter DataverseTests`.

Full documentation: [docs/en/database.md](docs/en/database.md).
