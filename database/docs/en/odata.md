# OData: reads and aggregates

Query options translated into SQL. [Back](database.md)

## Files

| File | Role |
|---|---|
| `OData/Filter.cs` | `$filter` → tree (`Comparison`, `Call`, `And`, `Or`, `Not`, `Literal`) |
| `OData/Query.cs` | reading a table, a row or the rows linked to a row, `$expand`, formatted values, aggregates |

## Filter

| Element | Form |
|---|---|
| comparison | `<property> eq\|ne\|lt\|le\|gt\|ge <literal>` |
| functions | `startswith`, `endswith`, `contains` (`<property>`, `'text'`), on a text column |
| logic | `and`, `or`, `not`, parentheses |
| literals | `'text'` (doubled apostrophe), number, `true` / `false`, `null`, GUID, date `2026-11-01`, ISO date and time (without time zone: UTC) |

Not parsed: the lambda operators `any` / `all` (filter on an N-N navigation, which Dataverse accepts): 400. The client filters from the other side of the relationship ([api](api.md#n-n-relationships)).

Property: Web API name (`_x_value` for a lookup); unknown: 400. Literal converted according to the column type (date compared to a date and time: UTC midnight); incompatible type: 400.

Blank column:

| Filter | Row with a blank column |
|---|---|
| `eq <value>`, `lt`, `le`, `gt`, `ge` | dropped |
| `ne <value>` | kept |
| `eq null` / `ne null` | kept / dropped |
| `not (…)` | exact inverse (two-valued logic) |

SQL: `coalesce(col <op> $p, 0)` (`1` for `ne`), `DATAVERSE` collation on a text.

## Reading

- `$select`: requested columns, primary key always returned; without `$select`: all.
- `$orderby`: `col [asc|desc]`, several separated by commas; texts by the `DATAVERSE` collation; then primary key (stable order across pages).
- `$top`: number of rows, without next page.
- Pages: 5000 rows at most (`Prefer: odata.maxpagesize=<n>` for fewer); `@odata.nextLink` (`$skiptoken`: position) while some remain, relative to the service root.
- `$expand`: lookups (N-1) only, `<navigation>[($select=…)]`: target row (or `null`), target table known; other navigation (1-N or N-N collection): 400 — linked rows are read by navigation.
- `Prefer: odata.include-annotations="OData.Community.Display.V1.FormattedValue"` (or `*`): `<property>@OData.Community.Display.V1.FormattedValue` for a choice (label), a multiple choice (labels separated by `; `), a boolean (label), a lookup (primary name of the target row). Dates and numbers: not formatted.
- Linked rows (`<set>(<id>)/<navigation>`): 1-N, rows whose lookup targets the row; N-N, rows associated through the intersect table. Same options.
- Row: `@odata.etag` (`W/"<versionnumber>"`), then the columns; blank: `null`.

## Aggregates

`$apply=[filter(<filter>)/]aggregate(<element>, …)`, element:

- `$count as <alias>`: number of rows;
- `<property> with sum|average|min|max|countdistinct as <alias>`; blank columns ignored; no value: `null`.

More than 50,000 filtered rows: refused (`AggregateQueryRecordLimit exceeded`), like Dataverse. Response: `{ "value": [ { <alias>: value, … } ] }`. `groupby` and the other transformations: 400.
