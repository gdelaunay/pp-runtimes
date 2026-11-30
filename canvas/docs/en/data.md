# Host data

The row and connector sources the host plugs into the library's ports: Dataverse (Web API), the tabular connectors (SharePoint, SQL Server, Excel), live action connectors, and authentication. `Data/` depends only on the library's model. Port contracts, table semantics and the in-memory test store: [`Pp.Canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas/src/branch/main/docs/en/stores.md). [Back](README.md)

## Files

| File | Role |
|---|---|
| `Data/Dataverse.cs`, `Data/DataverseStore.cs` | Dataverse tables, Web API v9.2 |
| `Data/TabularStore.cs` | SharePoint list, SQL Server table, Excel worksheet |
| `Data/Connections.cs` | environment connections, API addresses |
| `Data/ConnectorClient.cs` | live call of an action connector |
| `Data/TokenHandler.cs` | access token per request |

## Plugging the ports

`Apps.LoadAsync(path, AppOptions)` is the single path — `test`, `dev <app>` and an app opened from the page ([hosting](hosting.md#host-http)). The options come from the command line and apply to any app opened by the process.

| Option | What is plugged |
|---|---|
| none | the app's `tests/` data and mocked responses (the library's in-memory store) |
| `--dataverse <url>` | `DataverseStore` for the Dataverse tables; tabular sources stay in memory |
| `--env <url>` | `TabularStore` for a tabular source, `DataverseStore` for tables, `ConnectorClient` for action connectors; `Connections` built only when the app has connectors or tabular sources |

`--env` and `--dataverse` are exclusive (code 2). A local address is not tokenized: Dataworld answers like the Web API without authentication.

## Dataverse

`Dataverse(url, data, credential?)`: `HttpClient` on `<org>/api/data/v9.2/`, token `<org>/.default`. `Store(source)` → `DataverseStore`. `EnvironmentIdAsync()`: the Power Platform environment id (`RetrieveCurrentOrganization`).

`DataverseStore`: columns read = types `Text`, `Number`, `Boolean`, `Guid`, `Date`, `DateTime`, `Choice`, `Choices`, `Lookup` (`_x_value` attribute for a lookup), `Image` (its `<column>_timestamp` version alone, as `SourceImage`; empty without image).

| Operation | Web API |
|---|---|
| read | `$select`, pages of `Prefer: odata.maxpagesize` (5000 at most) followed up to the limit |
| query | `$filter`, `$orderby`; page of `Prefer: odata.maxpagesize=<size>`, next by `@odata.nextLink` (the token; Dataverse's absolute link or one relative to Dataworld's service root, followed on the environment host only); row count fixed: `$top`, no pagination |
| aggregate | `$apply=filter(…)/aggregate(… , $count as n)`; average = sum / count (truncated when integral); empty column excluded by a filter |
| add | `POST`, `Prefer: return=representation` |
| update | `PATCH <entity>(<key>)` without `If-Match`, `Prefer: return=representation` (upsert: a missing row is created with its key — form observed on the published player's network, which adds `odata.include-annotations=*`, of no use here); only the columns that differ from the known row; lookup: `@odata.bind`; cleared lookup: `"_<lookup>_value": null` in the same `PATCH`, with the `AutoDisassociate: true` header (observed on the player) |
| delete | `DELETE` (404: `false`, no error) |
| image | `GET <set>(<key>)/<column>/$value` (thumbnail), `?size=full` (full size; 204 when the column does not keep it: no image) |

Choices: label ↔ value from the app's metadata (Yes/No: boolean value). Date: `yyyy-MM-dd`; date-time: UTC ISO. Server error: `RejectedException` (the server's message).

### Many-to-many relations

| Operation | Web API |
|---|---|
| related rows | `GET <set>(<key>)/<navigation>?$select=<target key>` (lazy, bounded by the row limit) |
| relate | `POST <set>(<key>)/<navigation>/$ref`, body `{ "@odata.id": "<other>(<related key>)" }`; already there: **412**, ignored (the player does not make it an error); row or target missing: 404 |
| unrelate | `DELETE <set>(<key>)/<navigation>(<related key>)/$ref`; absent: 204, no effect |

Contract observed on Dataworld (Dataverse's mirror, [api.md](https://forgejo.gdelaunay.fr/gdelaunay/pp-dataworld/src/branch/main/docs/en/api.md)). `$expand` of an N-N navigation and lambda filter (`any` / `all`) of an N-N navigation: not supported by the server, with no consequence — Studio refuses an N-N column in a condition.

### Attachments

Notes (`annotation`) of the row carrying a document, like the player (observed):

| Operation | Web API |
|---|---|
| read | `GET annotations?$select=annotationid,filename&$filter=_objectid_value eq <key> and isdocument eq true&$orderby=createdon`; `AbsoluteUri`: `<org>/api/data/v9.0/annotations%28<id>%29?%24select=documentbody%2Cmimetype` |
| attach | `POST annotations`, body `subject` and `filename` (the name), `mimetype`, `documentbody` (base64), `objectid_<table>@odata.bind` |
| detach | `PATCH annotations(<id>)`, `documentbody` and `filename` to `null`: the note stays, without a document (the player does not delete it) |

## TabularStore

`TabularStore(connections, source)`: the tabular connector protocol, `<connection><BaseUrl>/datasets/<set>/tables/<table>/items[/<key>]` (set encoded twice; Excel key by its key column). Connection: `Connections.UrlAsync(api, Tabular.Connection)`.

- Read: `$top`, `$filter`, `$orderby`; page of `$top=<size>`, next by `@odata.nextLink` (the token; SharePoint: `$skiptoken` on the last row's `ID`), followed on the origin of the page read only; row count fixed and non-delegated read: pages followed until reached. Columns read: typed, outside `{…}` (system); columns written: outside `ReadOnly`.
- Aggregate: `$apply=filter(…)/aggregate(col with function as v)`; no value: 0.
- OData v3 (SharePoint, `BaseUrl` = `/`): `substringof`, `datetime'…'`. OData v4 (SQL Server, Excel, `/v2`): `contains`, ISO literal; date-time without zone: as is.
- Record (choice, person) as an object, table as an array (read and write); unreadable date: its text, which the engine reads as an error.
- Writes: `POST`, `PATCH`, `DELETE` of the row. Body of known size (the service refuses a stream). No upsert: `PATCH`ing a missing row returns the service's error; `DELETE` of a missing row (404): `false`.
- Error response: `RejectedException` (`<table>: <service message>`).
- Many-to-many relations: not supported (no relation on a tabular connector); a tabular source carries no N-N column, `RelatedKeys` / `RelateAsync` / `UnrelateAsync` raise an explicit error.
- Attachments (SharePoint list, `{Attachments}` column): `GET …/items/<id>/attachments`, `POST …/attachments?displayName=<name>` (raw file, at its type), `DELETE …/attachments/<encoded Id>`; `Reference` = `…/attachments/<encoded Id>/$value`.
- Values of a choice column (`ValuesAsync` of the `IChoiceValues` port, read by `__Choices`): `GET …/tables/<table>/entities/<id>`, `value[].Value`.

## Live action connectors

`ConnectorClient(connections)` (live mode) as an `IConnectorService`: connection = `Connections.UrlAsync(connector.Api)`. Path without `/{connectionId}`, path / query (escaped) / header parameters, body fields as JSON (body of known size: the service refuses a stream). Defaults for missing required parameters (`Content-Type` header). Error response: `RejectedException` (the service's message). Image: data URI.

`Connections(environment, credential)`: `Http` (`apihub.azure.com` token) to call the connectors; `UrlAsync(api, connection?)`: the API's address (`primaryRuntimeUrl` of the Power Apps API, `service.powerapps.com` token) + connection: the app's when it is `Connected` in the environment, otherwise the first `Connected` one. None: `RejectedException`. Resolution cached. `Message(text)`: the message of an error response (`error.message`, `message`, `Message`).

## TokenHandler

`DelegatingHandler`: adds `Authorization: Bearer` to every request, token kept until 5 minutes before expiry. Credential: `DefaultAzureCredential` (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` in CI, `az` session in dev).

## Extending

- New source: an `ITableStore` class in `Data/`, plugged by `RunContext.Store` in `Apps.LoadAsync`; nothing in the engine.
- New condition: translated in `DataverseStore.Filter` and `TabularStore.Filter`, along with `MemoryStore`'s in the library — the three must stay equivalent (live tests, [testing](testing.md#host-tests)).
- New column type: read / write conversion in each store.
- Another connector transport: an `IConnectorService` implementation provided by `RunContext.Connectors`.
