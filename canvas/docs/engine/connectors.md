# Connecteurs

Opérations des connecteurs d'action (Office 365 Users, connecteurs personnalisés…) appelées depuis les formules. Les connecteurs **tabulaires** (SharePoint, SQL Server, Excel) sont des tables : voir [stores](stores.md). [Retour](../engine.md)

## Fichiers

| Fichier | Rôle |
|---|---|
| `Loading/Wadl.cs` | WADL du `.msapr` → `Connector` ([loading](loading.md#wadl), [model](model.md)) |
| `Typing/ConnectorFunction.cs` | opération → fonction Power Fx, `IConnectorHost` |
| `Execution/Runtime.Connectors.cs` | appel : arguments → JSON → service → valeur |
| `Data/IConnectorService.cs` | `IConnectorService`, `SimulatedConnectors`, `ConnectorCase` |
| `Data/ConnectorClient.cs` | appel en direct |
| `Data/Connections.cs` | connexions de l'environnement ([stores](stores.md#connections)) |
| `Testing/ConnectorData.cs` | `tests/connectors/*.yaml` → `SimulatedConnectors` ([testing](testing.md#réponses-simulées)) |

## Typage

`ConnectorFunction.Create(connector, operation)` : fonction dans l'espace de noms `Connector.Name` (`'Utilisateursd’Office365'.MyProfileV2()`).

- Arguments : paramètres obligatoires en position (ordre de la WADL, champs du corps compris), optionnels dans un dernier argument record (champ inconnu ou de mauvais type refusé).
- Retour : `Type(connector, WadlType)` — scalaire (`string` / `image` → texte, `number` / `integer`, `boolean`, `dateTimeString` → date-heure, `dateString` → date), objet → record (noms valides, doublons écartés), tableau d'objets → table, tableau de scalaires → table à une colonne `Value`, type nommé → résolu dans `Connector.Types`, sinon `UntypedObject`. Profondeur bornée (`MaxDepth = 6`, réponses récursives). Sans réponse : booléen.
- Écriture (`Operation.Behavior`) : formules d'action seulement (`IsSelfContained` faux).

## Exécution

`Runtime.InvokeAsync(connector, operation, args, returnType)` :

1. Arguments → `named` (nom de paramètre → JSON) : obligatoires par position, champs non vides du record d'optionnels. `Json(FormulaValue)` : table à une colonne `Value` → tableau de scalaires, date → ISO 8601.
2. `RunContext.Connectors.InvokeAsync(...)` (à défaut `SimulatedConnectors.Empty`).
3. `RejectedException` : erreur `ErrorKind.Network` avec son message.
4. Sans type de réponse : `true`. Sinon `Value(json, type)` : champs absents vides, champs en trop ignorés, image en data URI ; type incompatible : `ErrorKind.InvalidJSON`.

## Services

**`SimulatedConnectors`** : `cases[connecteur][opération]` : premier `ConnectorCase` dont `Args` est contenu dans les arguments passés (`null` : tout appel). `Error` : `RejectedException`. Aucun cas : `RejectedException` « appel non simulé », avec les arguments.

**`ConnectorClient`** (en direct) : connexion = `Connections.UrlAsync(connector.Api)`. Chemin sans `/{connectionId}`, paramètres de chemin / requête (échappés) / en-tête, champs du corps en JSON (corps de taille connue : le service refuse un flux). Défaut des paramètres obligatoires absents (en-tête `Content-Type`). Réponse en erreur : `RejectedException` (message du service). Image : data URI.

## Étendre

- Nouvel emplacement de paramètre : `ParamLocation`, `Wadl.Read`, `ConnectorClient.InvokeAsync`.
- Nouveau type de réponse : `ConnectorFunction.Type`, `Runtime.Value` (lecture), `ConnectorData.Json` (simulation).
- Autre transport : une implémentation d'`IConnectorService` fournie par `RunContext.Connectors`.
