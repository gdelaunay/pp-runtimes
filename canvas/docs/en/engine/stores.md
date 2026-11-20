# Row sources

Provide the rows of a typed table and receive its writes: memory, Dataverse, tabular connector. `Data/` depends only on [model](model.md); the table semantics (cache, key, constraints) are in the runtime ([tables](tables.md)). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Data/ITableStore.cs` | contract, `RejectedException` |
| `Data/Associations.cs` | `SeedAssociation` (association from test data); in-memory tracking of N-N associations, shared between the two tables of a link |
| `Data/TableQuery.cs` | delegated query: `TableQuery`, `Condition`, `Order`, `Aggregate`, `Op` |
| `Data/MemoryStore.cs` | in-memory rows (test data) |
| `Data/Dataverse.cs`, `DataverseStore.cs` | Dataverse, Web API v9.2 |
| `Data/TabularStore.cs` | SharePoint list, SQL Server table, Excel table |
| `Data/Connections.cs` | connector service connections |
| `Data/TokenHandler.cs` | access token per request |

## `ITableStore` contract

| Member | Role |
|---|---|
| `Read(limit)` | first rows, up to the app's data row limit (`AppData.RowLimit`): non-delegated read |
| `QueryAsync(TableQuery, size, token?)` | `Page` of the query, sorted: `size` rows at most, the first one (null token) or the next one (`Page.Next` of the previous one; null: last page); fixed number of rows (`Top`): all in one page |
| `AggregateAsync(query, aggregate, column?)` | `Count`, `Sum`, `Average`, `Min`, `Max`; no value: 0; blank column ignored; average of an integer column truncated; `MaxAggregateRows` (50,000), except the count of a whole table (Dataverse: `RetrieveTotalRecordCount`) |
| `InsertAsync(values)` | row as the source saved it (generated key) |
| `UpdateAsync(key, changes)` | `null` clears the column; absent row: created with its key (upsert) |
| `DeleteAsync(key)` | `false`: the row is absent from the source |
| `RelatedKeys(navigation, key, limit)` | N-N relationships: keys of the associated rows of the other table (navigation = `Column.Name` of a `ManyToMany` column), up to the row limit |
| `RelateAsync(navigation, key, linkedKey)` | associate two rows; already associated: `RejectedException` (Dataverse 412) |
| `UnrelateAsync(navigation, key, linkedKey)` | disassociate; not associated: no effect |
| `ImageAsync(key, column, full)` | bytes of the image of a row whose column is `SourceImage` (thumbnail, or full size); `null`: no image. Dataverse only |
| `Attachments(key)` | attachments of a row (`SourceAttachment`: `Id`, name, `AbsoluteUri`, `Reference`: content address through the connector, SharePoint list), in the source's order |
| `AttachAsync(key, name, type, bytes)` | attach a file to a row |
| `DetachAsync(key, id)` | remove an attachment of a row |

**Row format** (also that of the test data): column (`Column.Name`) → `string`, `double`, `bool`, `DateTime`, `Guid`, list of labels (multiple choice), dictionary of fields (record column), list of dictionaries (table column). Choice as label, lookup as the `Guid` of the target row, absent column: blank. Key: `Guid` (Dataverse), `double` (SharePoint), text (Excel).

`RejectedException`: write or read refused by the source; the runtime turns it into a Power Fx error.

`Condition`: `Comparison(column, Op, value)` (`Eq`/`Ne` null: blank or not), `StartsWith`, `Contains`, `All`, `Any` (empty: no row), `Not`. `TableQuery(Where, OrderBy, Top)`.

## MemoryStore

Copy of the test rows. Reproduces the semantics measured live:

- read capped at the limit, pages of a query marked by their position (token), aggregate refused beyond `MaxAggregateRows` (`AggregateQueryRecordLimit exceeded`);
- texts compared ignoring case; Dataverse: also accents (`IgnoreNonSpace`); tabular connectors: accents significant;
- blank column: different from any value, neither lower nor greater, sorted before the values (after when descending); Dataverse choice sorted on the option's value (`OptionValues`), not the label;
- key generated on insertion (Dataverse: `Guid`; list: next number; Excel text: `Guid` as `N`), never changed; update of an absent row: created with its key (upsert, like Dataverse), owner included, refused for a tabular connector (`RejectedException`, like the service); deletion of an absent row: `false`;
- owner (`ownerid`, Dataverse table that has it): the current user, for the rows that have none and on insertion.
- attachments: per row, in insertion order; `AbsoluteUri`: `memory:<id>`.

**N-N relationships**: `MemoryStore` does not store the associations (they span two tables); it reads and writes them in an `Associations` shared between an app's `MemoryStore`s (created at the `Runtime`'s `Reset`, filled with the `SeedAssociation`s of the test data). The pair is stored in its canonical form (Entity1 key, Entity2 key) per intersect table, read from both sides. Player semantics: `RelateAsync` of an association already present and `UnrelateAsync` of an absent association do nothing.

## Dataverse

`Dataverse(url, data, credential?)`: `HttpClient` on `<org>/api/data/v9.2/`, token `<org>/.default` (local address: no token, compatible service from `database/`). `Store(source)` → `DataverseStore`. `EnvironmentIdAsync()`: Power Platform environment identifier (`RetrieveCurrentOrganization`).

`DataverseStore`: columns read = types `Text`, `Number`, `Boolean`, `Guid`, `Date`, `DateTime`, `Choice`, `Choices`, `Lookup` (`_x_value` attribute for a lookup), `Image` (only its version `<column>_timestamp`, as `SourceImage`; blank without image).

| Operation | Web API |
|---|---|
| read | `$select`, pages of `Prefer: odata.maxpagesize` (5000 at most) followed up to the limit |
| query | `$filter`, `$orderby`; page of `Prefer: odata.maxpagesize=<size>`, next one by `@odata.nextLink` (the token; absolute link from Dataverse or relative to the service root from Dataworld, followed on the environment's host only); fixed number of rows: `$top`, no paging |
| aggregate | `$apply=filter(…)/aggregate(… , $count as n)`; average = sum / count (truncated if integer); blank column dropped by a filter |
| insert | `POST`, `Prefer: return=representation` |
| update | `PATCH <entity>(<key>)` without `If-Match`, `Prefer: return=representation` (upsert: an absent row is created with its key — shape observed on the player's network, which adds `odata.include-annotations=*`, not used here); only the columns that differ from the known row; lookup: `@odata.bind`; cleared lookup: `"_<lookup>_value": null` in the same `PATCH`, with the `AutoDisassociate: true` header (observed on the player) |
| delete | `DELETE` (404: `false`, without error) |
| image | `GET <set>(<key>)/<column>/$value` (thumbnail), `?size=full` (full size; 204 if the column does not keep it: no image) |

Choice: label ↔ value from `AppData.OptionValues` (Yes/No: boolean value). Date: `yyyy-MM-dd`; date and time: UTC ISO. Server error: `RejectedException` (server message).

### N-N relationships

| Operation | Web API |
|---|---|
| linked rows | `GET <set>(<key>)/<navigation>?$select=<target key>` (lazy, bounded to the row limit) |
| associate | `POST <set>(<key>)/<navigation>/$ref`, body `{ "@odata.id": "<other>(<linkedKey>)" }`; already present: **412**, ignored (the player does not make it an error); row or target absent: 404 |
| disassociate | `DELETE <set>(<key>)/<navigation>(<linkedKey>)/$ref`; absent: 204, no effect |

Contract observed on Dataworld (mirror of Dataverse, [database/docs/en/api.md](../../../../database/docs/en/api.md)). `$expand` of an N-N navigation and lambda filter (`any` / `all`) on an N-N navigation: not supported by the server, without consequence: Studio refuses an N-N column in a condition ([delegation](delegation.md)).

### Attachments

Notes (`annotation`) of the row that carry a document, like the player (observed):

| Operation | Web API |
|---|---|
| read | `GET annotations?$select=annotationid,filename&$filter=_objectid_value eq <key> and isdocument eq true&$orderby=createdon`; `AbsoluteUri`: `<org>/api/data/v9.0/annotations%28<id>%29?%24select=documentbody%2Cmimetype` |
| attach | `POST annotations`, body `subject` and `filename` (the name), `mimetype`, `documentbody` (base64), `objectid_<table>@odata.bind` |
| remove | `PATCH annotations(<id>)`, `documentbody` and `filename` set to `null`: the note stays, without a document (the player does not delete it) |

## TabularStore

`TabularStore(connections, source)`: tabular connector protocol, `<connection><BaseUrl>/datasets/<dataset>/tables/<table>/items[/<key>]` (`Tabular.Encode`: dataset encoded twice; `KeyQuery`: Excel's key column). Connection: `Connections.UrlAsync(api, Tabular.Connection)`.

- Read: `$top`, `$filter`, `$orderby`; page of `$top=<size>`, next one by `@odata.nextLink` (the token; SharePoint: `$skiptoken` on the `ID` of the last row), followed on the origin of the page read only; fixed number of rows and non-delegated read: pages followed until reaching it. Columns read: typed, excluding `{…}` (system); columns written: excluding `ReadOnly`.
- Aggregate: `$apply=filter(…)/aggregate(col with function as v)`; no value: 0.
- OData v3 (SharePoint, `BaseUrl` = `/`): `substringof`, `datetime'…'`. OData v4 (SQL Server, Excel, `/v2`): `contains`, ISO literal; date and time without time zone (`Unzoned`): as is.
- Record (choice, person) as object, table as array (read and write); unreadable date: its text, which the runtime reads as an error.
- Writes: `POST`, `PATCH`, `DELETE` of the row. Body of known size (the service refuses a stream). No upsert: the `PATCH` of an absent row returns the service's error; `DELETE` of an absent row (404): `false`.
- Error response: `RejectedException` (`<table> : <service message>`).
- N-N relationships: not supported (no relationship on a tabular connector); a tabular source carries no N-N column, `RelatedKeys` / `RelateAsync` / `UnrelateAsync` raise an explicit error.
- Attachments (SharePoint list, `{Attachments}` column): `GET …/items/<id>/attachments`, `POST …/attachments?displayName=<name>` (raw file, with its type), `DELETE …/attachments/<encoded Id>`; `Reference` = `…/attachments/<encoded Id>/$value`.
- Choices of a list column (`ValuesAsync`, `Column.Values`): `GET …/tables/<table>/entities/<id>/values`, `value[].Value`.

## Connections

`Connections(environment, credential)`: `Http` (token `apihub.azure.com`) to call the connectors; `UrlAsync(api, connection?)`: API address (`primaryRuntimeUrl` of the Power Apps API, token `service.powerapps.com`) + connection: the app's if it is `Connected` in the environment, otherwise the first `Connected` one. None: `RejectedException`. Resolution cached. `Message(text)`: message of an error response (`error.message`, `message`, `Message`).

## TokenHandler

`DelegatingHandler`: adds `Authorization: Bearer` to each request, token kept until 5 minutes before its expiry. Credential: `DefaultAzureCredential` (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` in CI, `az` session in development).

## Extending

- New source: `ITableStore` class in `Data/`, plugged into `Program` (`RunContext.Store`).
- New condition: `Condition` + translation in `MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter` (the three stay equivalent: live `…Matches…` tests, see [testing](testing.md#engine-tests)).
- New column type: read / write conversion in each store.
