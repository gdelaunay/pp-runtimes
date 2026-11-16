# Connectors

Operations of action connectors (Office 365 Users, custom connectors…) called from formulas. **Tabular** connectors (SharePoint, SQL Server, Excel) are tables: see [stores](stores.md). [Back](../engine.md)

## Files

| File | Role |
|---|---|
| `Loading/Wadl.cs` | WADL of the `.msapr` → `Connector` ([loading](loading.md#wadl), [model](model.md)) |
| `Typing/ConnectorFunction.cs` | operation → Power Fx function, `IConnectorHost` |
| `Execution/Runtime.Connectors.cs` | call: arguments → JSON → service → value |
| `Data/IConnectorService.cs` | `IConnectorService`, `SimulatedConnectors`, `ConnectorCase` |
| `Data/ConnectorClient.cs` | live call |
| `Data/Connections.cs` | environment connections ([stores](stores.md#connections)) |
| `Testing/ConnectorData.cs` | `tests/connectors/*.yaml` → `SimulatedConnectors` ([testing](testing.md#mocked-responses)) |

## Typing

`ConnectorFunction.Create(connector, operation)`: function in the `Connector.Name` namespace (`'Utilisateursd’Office365'.MyProfileV2()`).

- Arguments: required parameters by position (WADL order, body fields included), optional ones in a last record argument (unknown field or wrong type refused).
- Return: `Type(connector, WadlType)` — scalar (`string` / `image` → text, `number` / `integer`, `boolean`, `dateTimeString` → date and time, `dateString` → date), object → record (valid names, duplicates dropped), array of objects → table, array of scalars → one-column `Value` table, named type → resolved in `Connector.Types`, otherwise `UntypedObject`. Bounded depth (`MaxDepth = 6`, recursive responses). Without response: boolean.
- Write (`Operation.Behavior`): behavior formulas only (`IsSelfContained` false).

## Execution

`Runtime.InvokeAsync(connector, operation, args, returnType)`:

1. Arguments → `named` (parameter name → JSON): required ones by position, non-blank fields of the optional record. `Json(FormulaValue)`: one-column `Value` table → array of scalars, date → ISO 8601.
2. `RunContext.Connectors.InvokeAsync(...)` (otherwise `SimulatedConnectors.Empty`).
3. `RejectedException`: `ErrorKind.Network` error with its message.
4. Without response type: `true`. Otherwise `Value(json, type)`: absent fields blank, extra fields ignored, image as data URI; incompatible type: `ErrorKind.InvalidJSON`.

## Services

**`SimulatedConnectors`**: `cases[connector][operation]`: first `ConnectorCase` whose `Args` are contained in the arguments passed (`null`: any call). `Error`: `RejectedException`. No case: `RejectedException` "call not mocked", with the arguments.

**`ConnectorClient`** (live): connection = `Connections.UrlAsync(connector.Api)`. Path without `/{connectionId}`, path / query (escaped) / header parameters, body fields as JSON (body of known size: the service refuses a stream). Default of the missing required parameters (`Content-Type` header). Error response: `RejectedException` (service message). Image: data URI.

## Extending

- New parameter location: `ParamLocation`, `Wadl.Read`, `ConnectorClient.InvokeAsync`.
- New response type: `ConnectorFunction.Type`, `Runtime.Value` (reading), `ConnectorData.Json` (mocking).
- Other transport: an implementation of `IConnectorService` provided by `RunContext.Connectors`.
