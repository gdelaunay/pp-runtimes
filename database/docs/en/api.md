# Web API

Routes, writes, metadata and errors, under `/api/data/v9.2/`, without authentication. [Back](database.md)

## Files

| File | Role |
|---|---|
| `Program.cs` | `serve` CLI: database, `.msapr` import, initial data, listening |
| `I18n.cs`, `en.json` | CLI and loading messages in French or English (`PP_LANG`, otherwise the system language); `T($"…")`, key: the French text |
| `Server.cs` | web application (listening address or test server) |
| `Api/WebApi.cs` | routes, `Prefer`, responses |
| `Api/Writes.cs` | creation, update, deletion, lookups, N-N associations |
| `Api/Definitions.cs` | `EntityDefinitions`; formatting of JSON collections (`$select`, `$filter`, `$expand`) |
| `Api/Platform.cs` | `WhoAmI`, organization, languages, solutions |
| `Api/ODataException.cs` | error returned to the client |

## Routes

| Method | Path | Response |
|---|---|---|
| `GET` | `` | entity sets |
| `GET` | `EntityDefinitions…` | metadata ([below](#metadata)) |
| `GET` | `WhoAmI`, `RetrieveCurrentOrganization(…)`, `RetrieveTotalRecordCount(…)`, `organizations`, `RetrieveProvisionedLanguages()`, `solutions` | platform ([below](#platform)) |
| `GET` | `<set>` | rows ([odata](odata.md#reading)), or aggregate with `$apply` |
| `GET` | `<set>(<id>)` | row; absent: 404 |
| `POST` | `<set>` | 204 and `OData-EntityId`; `Prefer: return=representation`: 201 and the row (`$select` honored) |
| `PATCH` | `<set>(<id>)` | 204 (200 and the row with `return=representation`); with the `AutoDisassociate: true` header (sent by the player), a lookup is also cleared by `"_<lookup>_value": null` |
| `DELETE` | `<set>(<id>)` | 204 |
| `GET` | `<set>(<id>)/<navigation>` | linked rows: 1-N (property of the table targeted by the lookup), N-N; same options as a read |
| `PUT` | `<set>(<id>)/<navigation>/$ref` | lookup set (`{ "@odata.id": "<set>(<id>)" }`) |
| `DELETE` | `<set>(<id>)/<navigation>/$ref` | lookup cleared |
| `POST` | `<set>(<id>)/<navigation>/$ref` | N-N association (`{ "@odata.id": "<set>(<id>)" }`); already present: 412 |
| `DELETE` | `<set>(<id>)/<navigation>(<id>)/$ref` | N-N association removed (absent: no effect) |

Accepted options: `$select`, `$filter`, `$orderby`, `$top`, `$skiptoken`, `$apply`, `$expand` (lookups); any other (`$count`…): 400. Key: GUID only (alternate key: 400). Unknown entity set: 404.

## Writes

Body: logical name → value; `<navigation>@odata.bind`: `/<set>(<id>)` (or full URL), target row checked if its table is known (otherwise kept as is); other annotations (`@…`) ignored.

- Unknown property, or lookup written directly: 400 (`Invalid property…`).
- Calculated column, or not editable on creation (`IsValidForCreate`) / on update (`IsValidForUpdate`): ignored. The primary key can be given on creation.
- **Creation**: key provided or GUID generated; key already taken: 412. Missing boolean: its default value.
- **Update**: `If-Match: *`: existing row required (404 otherwise); `If-Match: W/"<n>"`: row version required (412 otherwise); `If-None-Match: *`: creation only (412 if the row exists); with neither: creation if the row does not exist (upsert).
- **Deletion**: absent row: 404. Rows targeting it, depending on the relationship: `Cascade` deleted (recursively), `RemoveLink` detached, `Restrict` deletion refused (400), `NoCascade` left; the row's N-N associations removed. In one transaction.

System columns set by the service, if the table has them:

| Column | Creation | Update |
|---|---|---|
| `createdon`, `modifiedon` | now (UTC) | `modifiedon` |
| `createdby`, `modifiedby` | service user | `modifiedby` |
| `ownerid`, `owninguser` | service user (unless `ownerid@odata.bind`) | |
| `versionnumber` | next of the table | next |
| `statecode` | 0 | set, or the one of the `statuscode` set |
| `statuscode` | default status of the state | set; state alone set: its default status |

Service user: fixed GUID, the one of `WhoAmI`.

## Notes (annotation)

Built-in table (`Schema/Annotation.cs`), outside the `.msapr`: the `annotations` set, like Dataverse — the canvas runtime reads and writes row attachments there (`Attachments` column). Read and written like any table.

| Column | Role |
|---|---|
| `annotationid` | key |
| `subject`, `filename`, `mimetype`, `documentbody` | subject, file name, type, content (base64) |
| `isdocument` | maintained by the service: true when `documentbody` is set |
| `objectid` (`_objectid_value`) | targeted row, set by `objectid_<table>@odata.bind`; `objecttypecode`: logical name of its table |
| `createdon`, `modifiedon`, `versionnumber` | system columns |

- Lookup to each known table (navigation `objectid_<table>`, `Cascade`): deleting a row deletes its notes.
- Documents of a row: `GET annotations?$filter=_objectid_value eq <key> and isdocument eq true&$orderby=createdon`.
- Removing a document: `PATCH annotations(<id>)` with `documentbody` and `filename` set to `null` — the note remains, `isdocument` false (the player does not delete it).

## N-N relationships

Shape in the `.msapr` and kept by the database: [schema](schema.md#n-n-relationships). Contract for the client: `<navigation>` is `Entity1NavigationPropertyName` (seen from table 1) or `Entity2NavigationPropertyName` (seen from table 2); the linked rows are read from both sides. `<other>` and `<otherId>`: entity set and key of a row of the other table.

| Purpose | Request | Response |
|---|---|---|
| read the linked rows | `GET <set>(<id>)/<navigation>` | rows of the other table, like a read ([odata](odata.md#reading)) |
| associate | `POST <set>(<id>)/<navigation>/$ref`, body `{ "@odata.id": "<other>(<otherId>)" }` | 204; association already present: **412** `0x80040237` (`Cannot insert duplicate key.`); row or target absent: 404 `0x80040217`; unexpected target entity set: 400 |
| disassociate | `DELETE <set>(<id>)/<navigation>(<otherId>)/$ref` | 204; association absent: no effect (204) |

Deleting a row removes its associations on both sides ([writes](#writes)).

Not supported: `$expand` of an N-N navigation (`$expand`: lookups only, [odata](odata.md#reading)) and the lambda operators on an N-N navigation (`$filter=<navigation>/any(c:c/<column> eq …)`, `all`: not parsed, 400). A client that wants to filter on an N-N link delegates it from the other side (`GET <other>(<otherId>)/<navigation>`) or filters after reading the associations.

## Metadata

`EntityDefinitions`: `EntityMetadata` of each table as kept ([schema](schema.md)), read-only (other methods: 405).

| Path | Response |
|---|---|
| `EntityDefinitions` | tables; `$filter` on simple properties (`EntitySetName eq '…'`) |
| `EntityDefinitions(LogicalName='<table>')`, `EntityDefinitions(<MetadataId>)` | one table; unknown: 404 |
| `…/Attributes`, `…/ManyToOneRelationships`, `…/OneToManyRelationships`, `…/ManyToManyRelationships`, `…/Keys` | collection of the table |
| `…/Attributes/Microsoft.Dynamics.CRM.<Type>AttributeMetadata` | columns of that type (`Picklist`, `Boolean`, `DateTime`…) |
| `…/Attributes(LogicalName='<column>')` | one column |

- `$select`: simple properties (all without `$select`), `MetadataId` always.
- `$expand`: `Attributes`, `Keys`, relationships; `OptionSet`, `GlobalOptionSet` of a column; nested options `$select`, `$filter`, `$expand` (separated by `;`).
- Properties absent from the `.msapr`: `Keys` (empty collection), and what Studio does not save.

## Platform

Derived from the schema, for clients that read an environment's context (pp-toolkit):

| Path | Response |
|---|---|
| `WhoAmI` | `UserId` (service user), `BusinessUnitId`, `OrganizationId` |
| `RetrieveCurrentOrganization(…)` | `Detail`: `EnvironmentId`, `OrganizationId`, names |
| `RetrieveTotalRecordCount(EntityNames=[…])` | `EntityRecordCountCollection`: `Keys` (known tables), `Values` (row count, exact: Dataverse returns a cached count) |
| `organizations` | one organization; `languagecode`: most frequent language of the labels |
| `RetrieveProvisionedLanguages()` | languages of the labels |
| `solutions?$filter=uniquename eq '<name>'` | the requested solution (Dataworld has no solutions: any requested solution exists); `publisherid` (`$expand`): most frequent prefix of the custom columns, prefix of their choice values |

## Errors

`{ "error": { "code": "0x…", "message": "…" } }`, Dataverse codes and messages:

| Case | Status | Code |
|---|---|---|
| syntax, invalid property or value | 400 | `0x80060888` |
| validation (length, bounds, options) | 400 | `0x80044331` |
| absent row (`<table> With Id = <id> Does Not Exist`) | 404 | `0x80040217` |
| key already taken, N-N association already present | 412 | `0x80040237` |
| different version | 412 | `0x80060882` |
| deletion forbidden (`Restrict`) | 400 | `0x80040227` |
| aggregate over more than 50,000 rows | 400 | `0x8004E023` |

The runtime's Dataverse client turns these errors into Power Fx errors (`Errors`), with the message.
