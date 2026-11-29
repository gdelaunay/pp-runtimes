# Dataworld: documentation

Overview and quickstart: [README](../../README.en.md).

| Page | Content |
|---|---|
| [schema](schema.md) | `.msapr`, metadata, column types, merge across apps |
| [storage](storage.md) | SQLite database, value storage, Dataverse comparisons |
| [odata](odata.md) | `$filter`, reads, pages, aggregates |
| [api](api.md) | routes, writes, system columns, metadata, solutions, errors |
| [seed](seed.md) | initial data (`--data`) |

## Role

A service that answers like the Dataverse Web API (`/api/data/v9.2/`), on SQLite. Use: run an app on a local database (development, preview, CI, offline).

```
app.msapr ──┬──> pp-canvas-runtime (typing, formulas) ──HTTP Web API───────┐
            └──> dataworld (schema, SQLite) <──────────────────────────────┘
data/*.yaml|csv ──> dataworld (if database empty)  ·  pp-toolkit (pp data) ──HTTP──> dataworld
```

- **Canvas = client, Dataworld = service**, as in Power Platform: Dataverse exists independently of the apps, an app calls it through the Web API. No code reference between the two, only the protocol.
- **The `.msapr` is enough**: the runtime takes the formula types from it, Dataworld the table schema.
- **pp-toolkit alongside**: Dataworld is driven like an environment (`pp data`).

## With the canvas runtime

`pp-canvas-runtime test <app> --dataverse http://localhost:5555`: the app's Dataverse tables are read and written in Dataworld by the runtime's Dataverse client (`Data/DataverseStore`), without a token on a local address. Tabular connector tables and connectors remain mocked.

The data persists from one test case to the next, as in an environment. Isolated tests (data reset for each case) remain those of the in-memory runtime (`tests/data`).

## With pp-toolkit

Dataworld is an environment for `pp data`: address `http://localhost:5555` in the `environments` of `pp.config.json`.

- `pp data push` (plan, `--destructive`): seed and adjust the data, N-N relationships included;
- `pp data pull`, `pp data query`: read the data back;
- `pp data pull` from a real environment, then `push` to Dataworld: realistic data, designated by their key.

What it reads: `EntityDefinitions` ([api](api.md#metadata)), solution context (`solutions`, `organizations`, `RetrieveProvisionedLanguages`: [api](api.md#platform)), rows with `$expand` of lookups and formatted values ([odata](odata.md#reading)). Checked with pp-toolkit: plan, push, replan without differences, destructive push (cascade), YAML and CSV pull, query.

Limits:

- read-only schema: no `pp tables push`; it comes from the `.msapr` files;
- `pp data pull` of a table with a lookup to a table absent from Dataworld (`account`…): column dropped by pp-toolkit, with a warning.

## Principle: Dataverse semantics

**A query selects the same rows as on Dataverse**, otherwise "it works locally, it breaks in production". The semantics are observed live by the runtime's tests (`DataverseTests`); they pass identically against Dataworld, `DelegationMatchesMemory` included (same results as the runtime's in-memory table). Details: [storage](storage.md#comparisons), [odata](odata.md), [api](api.md#writes).

## What Dataworld is not

- **Not a rehosting of Dataverse**: neither its code, nor the managed service, nor solutions and ALM. Implementing an OData interface is a right (open standard), rehosting a Microsoft service is not.
- **Not a CRM database**: no business logic, processes, plug-ins, workflows, row-level security or roles. An app that depends on server-side processing does not behave the same there: expected.
- **Not a license workaround**: when the data is in Dataworld, no Microsoft service is called; a consequence of the design, not a commercial argument ([runtime ROADMAP](../../../canvas/ROADMAP.md), "Et autour", in French).

Not supported: tabular connector tables, views as sources (`CdsView`), custom actions and APIs, calculated and rollup columns (read empty; to be evaluated later by Power Fx), images, schema changes, authentication.

## Tests

`dotnet test database/Dataworld.slnx`: test server (`Microsoft.AspNetCore.TestHost`) on an in-memory database, schema and data from `tests/fixtures`.

- `tests/WebApiTests.cs`: app `Donnees.msapr` (copy of the runtime fixture) and data `data/`; pp-toolkit's requests are reproduced there as is.
- `tests/ManyToManyTests.cs`: N-N relationships on a real schema, `Dataverse.msapr` (copy of the runtime's `Dataverse` fixture) — the only app in the repository with two tables linked by an N-N relationship (`pptst_ppessai ↔ contact`); data `dataverse/` with a `ManyToMany` key. The shapes this app does not carry (relationship of a table to itself, several relationships between the same two tables, navigation distinct from the intersect) are added to its schema in the tests concerned.

Against the runtime (`PP_CANVAS_ENV=http://localhost:5555`, one instance per suite — [testing](../../../canvas/docs/en/testing.md#host-tests)):

- `DataverseTests`: `dataworld serve tests/fixtures/Donnees.msapr --db :memory: --data tests/fixtures/data` (row `DATA-001` and linked tasks provided by `data/`).
- `DataverseN2NTests`: `dataworld serve tests/fixtures/Dataverse.msapr --db :memory: --data tests/fixtures/dataverse` (same app and same data as the runtime's `N2N` fixture).

The two `.msapr` files are copies of runtime fixtures, which are authoritative: `Donnees.msapr` from `apps/Donnees/`, `Dataverse.msapr` from the export `apps/Dataverse/pptst_testcomposants_533cd_DocumentUri.msapr` (of which `apps/N2N/N2N.msapr` is also a copy).

## Leads

- **Schema editable by `pp tables push`** (distant): metadata writes (`POST`/`PUT` `EntityDefinitions` and `…/Attributes`, `RelationshipDefinitions`, `GlobalOptionSetDefinitions`, `…/Keys`, actions `InsertOptionValue`/`UpdateOptionValue`/`DeleteOptionValue`, `PublishXml`), SQLite table updated accordingly. Today the schema comes only from the `.msapr` files.
- **Postgres** (shared database) and **SQL Server**: DDL per dialect.
- **Simplified model-driven**: CRUD UI on the schema (views and forms from the `.msapr`).

## To check

- **Alternate keys**: absent from the observed `.msapr` files (`Keys` empty); to confirm on a table that has some.
- **Name**: Dataworld is a working name, to check against trademarks before any showcase.
