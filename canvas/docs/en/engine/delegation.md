# Delegation

Runs filters, sorts, searches, counts and aggregates in the source (all its rows) instead of the cached rows, like Power Apps. Part of `Runtime` (`partial`): `Execution/Runtime.Delegation.cs`. [Back](../engine.md)

## Principle

Transformation of the Power Fx IR (`IRTransform` "délégation", registered in `RecalcEngine.IRTransformList`): a delegable call becomes `__Query(T, values…)` (rows) or `__Aggregate(T, values…)` (number). What does not translate stays evaluated by the engine on the cached rows (the app's data row limit at most, `AppData.RowLimit`).

- The calls compose from the inside out: `FirstN(Sort(Filter(T, …), …), n)` = one query.
- Nothing composes after a fixed number of rows (`FirstN`, `LookUp`, `First`).
- The row-independent subexpressions (values) stay evaluated by the engine, read by position at run time.

## In the runtime, not in a package

Dataverse tables and connectors are read and called by the runtime itself, without the Power Fx packages meant for it: `Microsoft.PowerFx.Dataverse` (latest version 1.3.2, May 2025) is built against Power Fx 1.3.1 and does not load with 1.8.1 (`DataverseDelegationParameters`: `TypeLoadException`), depends on the engine's internals and goes through the SDK, not the Web API; `Microsoft.PowerFx.Connectors` starts from a connector's OpenAPI description, whereas the app only carries its WADL (Studio's). Power Fx 1.8.1 provides the delegation abstraction (`IDelegatableTableValue`, `DelegationParameters`), not the rewriting of formulas into queries: it is written in `Runtime.Delegation`, and also serves the other sources.

## Elements

| Element | Role |
|---|---|
| `Delegation` | `IRTransform`: `Rewriter` on the whole IR |
| `Rewriter.Visit(CallNode)` | recognizes the call and adds it to the plan |
| `Plan` | table, source, values, converters, `TableQuery` factory, `Limited` (fixed count), `Filtered` |
| `Builder` | composes a step: `Where`, `Search`, `Sort`, `SortByColumns`, `Top`, `Aggregable` |
| `ScopeUse` | does the subexpression read the scope's row? |
| `QueryFunction` | `__Query` / `__Aggregate`: runs the plan on the `SourceTable` ([tables](tables.md)) |
| `QueryTable` | rows of `__Query`, read from the source by pages of 100 on demand: `LoadAsync(n)` for a gallery (no cap), `Rows` for any other read (up to the app's row limit; fixed number of rows: all); first page read at the call, a refusal of the source makes the formula's error |

`PlanOf`: table with a primary key (`runtime.Source(name)`), or delegated query already built.

## Delegated calls

| Call | Source |
|---|---|
| `Filter`, `Search`, `Sort`, `SortByColumns`, `FirstN` | Dataverse and tabular connector |
| `LookUp`, `First` | same (one-row query) |
| `CountRows`, `CountIf` | Dataverse only (never on a tabular connector: `IsBlank`, `CountRows`, `CountIf` evaluated on the cache) |
| `Sum`, `Average`, `Min`, `Max` of a number column | same, if the row count is not fixed and the source can aggregate |

## Translatable conditions (`Where`)

Comparison of a column (text, number, boolean, date, choice, guid, key of a lookup `Projet.'Projet pp'`) with a row-independent value, `IsBlank` (Dataverse), comparison with `Blank()` (tabular connector: `eq null`), `StartsWith`, `in` (contained text, list of values), `And`, `Or`, `Not`. Sort: text, number, boolean, date, guid column.

`Allows(function, column?)`: Dataverse accepts everything the types allow; a tabular source only what Studio saved (`Tabular.Functions` for the source, `Tabular.Filters` per column, `Tabular.Sortable`). Several conditions: `Combinable` (if the source has `and`; Excel: a single condition per query).

## Query

`TableQuery(Where, OrderBy, Top)` ([stores](stores.md)): `Where` is a tree of `Condition` (`Comparison`, `StartsWith`, `Contains`, `All`, `Any`, `Not`). Null `Top`: all rows. Empty `Any`: no row.

## Technical limits

What `Builder` does not translate stays evaluated on the cache; the list of non-delegated forms is in [support](../support.md#delegation). Two constraints come from the sources:

- N-N column: never in a condition, Studio refuses to read it in a table function's row scope, the runtime too ([support](../support.md#tables)); nothing to delegate.
- Dataverse count and aggregates: 50,000 rows at most (`MaxAggregateRows`), `Sync` error beyond; except the count of a whole table, read by `RetrieveTotalRecordCount` (cached count, without cap).

## Extending

- Delegated function: `case` in `Rewriter.Visit`, method in `Builder` if it composes the query.
- Condition or operator: `Builder` (translation), `Condition` if new node, and the three translations in the [stores](stores.md) (`MemoryStore.Matches`, `DataverseStore.Filter`, `TabularStore.Filter`).
