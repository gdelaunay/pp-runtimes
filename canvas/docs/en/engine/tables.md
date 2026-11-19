# Tables

Typed tables (Dataverse, tabular connectors) and collections: values, cache, writes, constraints, lookups and relationships, write errors. Parts of `Runtime` (`partial`). The rows come from a [store](stores.md); delegated reads: [delegation](delegation.md). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Execution/Runtime.Data.cs` | typed table: `SourceTable`, lookups, relationships, conversions, constraints, `Validate`, `Defaults`, `Relate` |
| `Execution/Runtime.Attachments.cs` | attachments of a row: reading (`AttachmentTable`), writing after the row |
| `Execution/Runtime.Tables.cs` | `Remove`, `RemoveIf`, `UpdateIf`, `Update`, `GroupBy`, `Ungroup`, `Collection` |
| `Execution/Runtime.Functions.cs` | `Errors`, `Revert`, `DataSourceInfo`, `RecordInfo` |

## Creation

`DataTable(name, type)` (at `Reset`): source with primary key → `store = RunContext.Store(source)` or `MemoryStore` on the test data (owner: `EntraObjectId` of `User()`), then `SourceTable` on `store.Read(AppData.RowLimit)`. Without key: `SourceTable` without store (cache only).

A collection (`Collect` variable) is a `Collection`: in-memory `TableValue`, each write of which invalidates its variable; `Copy(variable)` for `Set` / `UpdateContext` (`Stored`).

## SourceTable

`TableValue` that keeps its rows (`Current`) in cache, like Power Apps between two `Refresh`es.

- **Write**: in the store, then in the cache. `PatchCoreAsync`, `AppendAsync`, `RemoveAsync`. The engine copies the table before each change and stores the copy in its variable: the copy keeps the store. `Detach(variable)` (`Stored`, used by `Set` / `UpdateContext`): copy without store.
- **Reactivity**: each table carries its variable's atom (`v:<name>`); any write (`PatchCoreAsync`, `AppendAsync`, `RemoveAsync`, `ReplaceFieldAsync`, `Refresh`) invalidates it, with the cells that read it ([runtime](runtime.md#reactivity)). Lookups and relationships read the linked table through `CurrentRows`, which records this atom.
- **Row found** (`IndexOf`): by primary key, otherwise by its simple-value fields (the engine's comparison fails on image, file and relationship columns).
- **Patch**: key never changed. Base record without key (`Patch(T, Defaults(T), …)`): the row is created with its default values and `AppendAsync` (re)enters the cache. Row with a key not found (deleted meanwhile, invented key): recreated with **only the changes and the key** — the other fields of the base are not taken (observed on the player: a choice column and a currency one without default stay blank, a column with a default takes its default, the owner becomes the writing user — set by the platform, not by the `PATCH`) — as Dataverse does (upsert). With a key, the source is first queried by the key: row present (outside the cache, delegated query): updated, the cache stays as is; absent: `UpdateAsync` receives the changes (`Merged`, read-only and blank columns excluded), the source and the cache have the same row. `Merged`: the changes first; the base lends its fields except in the recreation of a row with key, where it only lends the key. Tabular connector table: no upsert, the service's error is returned.
- **`Refresh`**: rereads the store. **`Clear`, `ClearCollect`**: refused.
- **Delegated read**: `QueryAsync(TableQuery)` (a `QueryTable`, [delegation](delegation.md)), `PageAsync` (one page), `AggregateAsync(...)`: rows read in the store outside the cache. `All`: all rows as a delegated query, those of a gallery whose `Items` is the table (read again after a `Refresh`). No value: blank, or division by zero for an average.
- Write refused by the store (`RejectedException`): `ErrorValue` `ErrorKind.Sync` (`Write`).

## Conversions

- `Row(source, row, type)`: store row → record of the table's type. `Field`: 1-N relationship = rows of the linked table whose lookup targets the row (`RelatedTable`); N-N relationship = rows of the other table associated with the row (`RelatedManyTable`); lookup = `LinkedRecord`.
- Attachments (`Runtime.Attachments`): `{Attachments}` column = `AttachmentTable`, read from the store on first enumeration then kept per row. Written separately, after the row (`Patch`, `Collect`, `SubmitForm`): the wanted table is compared by `Value` with the row's attachments, a missing attachment is removed (`DetachAsync`), a dropped file is attached (`AttachAsync`, name from `Name`, `DisplayName` or the drop), then the row is read again.
- `Value(column, value, type)`: store value → Power Fx value. Lookup to an absent table or to several (owner): set, without fields read.
- `Raw(source, record)`: record → store row; stored columns present, blank as `null`, name or display name of the field. Multi-table lookup: never written. Record / table (choice, person): fields set.
- `LinkedRecord`: target row reread at each access; its key alone if deleted. `RelatedTable`: rows of the linked table (`Source`, `Target`, `Lookup`). `RelatedManyTable`: rows of the other table whose keys are associated (`Source`, `Target`, `Navigation`) — the linked keys come from the store (`RelatedKeys`: in-memory tracking, or read by navigation live), not from a lookup in the cache. `Lazy` / `RecordView`: conversion to the type when reading each field (depth bounded by `Types.LinkDepth`, an immediate conversion would follow the relationships endlessly).

## Constraints

| Check | When | Error |
|---|---|---|
| text > `MaxLength` | write | `ConstraintViolated`, `Column` set |
| required column blank | insertion in a tabular connector table (even with a SQL Server default value) | `MissingRequired` |
| required column blank, key | `Update` of a Dataverse table | `MissingRequired`; key set: `GeneratedValue` |

`Validate(T, "column", value)` and `Validate(T, row, changes)`: `Violation` checks in order `Required` (blank; `""` is set), `MaxLength`, `MinValue`, `MaxValue`, with Studio's messages. Record form: each column of the changes, in the written order, which the record keeps (`GetOriginalFieldsAsync`). Collection: always blank.

`Defaults(T)`: record of the shape of `T`, default values from the `.msapr`, blank otherwise.

## Relationships

`Relate(relationship, row)` / `Unrelate`:

- **1-N** (on a `RelatedTable`): the lookup (`ReferencingAttribute`) of the target row in the linked table is set to the relationship's row, or cleared (`Unrelate`, only if it targets this row). Not found or outside the relationship: `NotFound`, nothing changed.
- **N-N** (on a `RelatedManyTable`): the association goes through the store (`RelateAsync` / `UnrelateAsync`), like the player — see [stores](stores.md#n-n-relationships). The target row is first found in the linked table's cache as for `Patch`: not found → `NotFound`, nothing changed (rule observed identical to 1-N). Already associated (`Relate`) or not associated (`Unrelate`): no effect, no error (observed on the player). Once the association is written, the atoms of both tables are invalidated for [reactivity](runtime.md#reactivity).

**Limit**: in the cases where the Power Apps formula could differ from the source (`Relate` of an association already present, `Unrelate` of an absent association), the runtime applies the source's semantics, measured live — not observed on the player ([support](../support.md#tables)).

## Modifications

`Runtime.Tables`: conditions and changes evaluated on all rows before the first write; the writes go through the table.

- `Remove(T, rows…)`, `Remove(T, table)`, `RemoveFlags.All` (all copies, collections). Row deleted by its key, cached or not; absent from the source (`DeleteAsync`: `false`) or not found: `NotFound` (Studio's message, `RemoveNotFound`), the row leaves the cache, the previous ones stay removed. Replaces the engine's.
- `RemoveIf(T, c…)`: rows whose conditions are all true.
- `UpdateIf(T, c, changes, …)`: changes of the first true condition, evaluated in the row; each row written even after a failure; errors of all rows.
- `Update(T, old, new, RemoveFlags.All?)`: row replaced entirely, absent columns blank.
- `GroupBy(T, c…, g)`: one row per distinct value (compared by `Same`), order of first appearance; `Ungroup(T, g)`: one row per row of `g`, columns of `T` take priority.
- `Collection`: target row found by `Same` (table columns ignored: the engine fails on them); `Remove` removes the first copy, all with `All`; row not found: `NotFound` ("L’enregistrement spécifié est introuvable.", Studio's banner). `Patch` of a row not found: the engine adds only the changes (like Studio).
- `InRow(argument, row)`: evaluates an `L` argument ([typing](typing.md#canvaslibrary)) in the row.

## Write errors

- `__Track("T", "Patch", expr)` (rewrite of `Patch`, `Collect`, `Update`, `UpdateIf` on a table) receives the write's error instead of propagating it, and records it.
- `Rejection(Column, Record)` attached to each error (`_rejections`); `Rejected(...)` builds the `ErrorValue`.
- `_sourceErrors[table]`: errors kept per row. A failure replaces those of its row and adds its own (one per rejected column or row); a successful write clears those of its row. Collections: no source error.
- `Errors(T, record?)`: table `Record`, `Column` (Web API name), `Message`, `Error`. `Revert` clears them. The `Remove` of a row not found does not appear there.
- `DataSourceInfo(T, info, column)`: `DisplayName`, `Required`, `MaxLength`, `MinValue`, `MaxValue` from the `.msapr`; permissions always true; collections: everything allowed. `RecordInfo`: true on a Dataverse row, false on an empty record, error elsewhere.

## Extending

- New constraint checked on write: `Runtime.Data` (near `TooLong`), and `Violation` for `Validate`.
- New column type: `Row` / `Value` / `Raw`, and the [stores](stores.md).
- New modification function: `Runtime.Tables`, signature in `CanvasLibrary` (`M` argument), `__Track` rewrite if the errors must be recorded.
