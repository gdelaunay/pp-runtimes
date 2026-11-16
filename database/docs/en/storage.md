# Storage

SQLite database and value conversions. [Back](database.md)

## Files

| File | Role |
|---|---|
| `Storage/Database.cs` | connection, metadata, tables, transactions, exclusive access |
| `Storage/Values.cs` | JSON ↔ storage, `$filter` literal → storage, checks |

## Database

- SQLite file (`--db`, created if it does not exist) or `:memory:`.
- `_dataworld_tables (logical_name, metadata)`: `EntityMetadata` of each table, JSON as received (merged across apps). The schema is read back at startup.
- One SQLite table per Dataverse table: logical name, one column per stored column, primary key as `PRIMARY KEY`.
- One intersect table per N-N relationship between two known tables: Dataverse name and columns (`IntersectEntityName`, GUID of each side), primary key on the pair.
- One HTTP request at a time (`Locked`); transactions by `BEGIN` / `COMMIT` (cascade delete, initial data, import).

## Values

| `Kind` | SQLite | JSON |
|---|---|---|
| `Text` | `TEXT` | text |
| `Integer` | `INTEGER` | integer |
| `Decimal` | `REAL` | number, rounded to `Precision` on write |
| `Boolean` | `INTEGER` 0 / 1 | `true` / `false` |
| `Date` | `TEXT` `yyyy-MM-dd` | `"2026-11-01"` |
| `DateTime` | `TEXT` UTC `yyyy-MM-ddTHH:mm:ssZ` | same; written with or without time zone (without: UTC) |
| `Guid`, `Lookup` | `BLOB` (16 bytes) | GUID as text |
| `Choice` | `INTEGER` | option value |
| `Choices` | `TEXT` sorted values, comma-separated | `"144950000,144950001"` |

Checked on write, with the Dataverse message: type (`Cannot convert the literal…`), maximum length (`…exceeded the maximum allowed length…`), bounds and options (`…is outside the valid range…`).

## Comparisons

Like Dataverse (observed live by the runtime's tests):

- **texts ignoring case and accents**: `DATAVERSE` collation and functions `dv_startswith`, `dv_endswith`, `dv_contains` (invariant `CompareInfo`, `IgnoreCase | IgnoreNonSpace`), registered when opening and applied in the queries, not in the DDL: the file stays readable by any SQLite tool;
- **blank column**: different from any value, neither lower nor greater (see [odata](odata.md#filter)); sorted before the values, after in descending order (SQLite's native order).
