// Service qui exécute les opérations des connecteurs (Model/Connector) : simulé (réponses des données de test) ou en direct
// (Data/ConnectorClient). Arguments par nom de paramètre, en JSON ; réponse JSON, null si l'opération ne renvoie rien. Appel
// refusé (erreur du service, appel non simulé) : RejectedException, que le runtime rend en erreur de la formule.
using System.Text.Json.Nodes;
using PpCanvas.Model;

namespace PpCanvas.Data;

interface IConnectorService
{
    Task<JsonNode?> InvokeAsync(Connector connector, Operation operation, IReadOnlyDictionary<string, JsonNode?> args);
}

// Réponse simulée d'une opération : appel dont les arguments contiennent Args (tous si null), réponse ou erreur
sealed record ConnectorCase(IReadOnlyDictionary<string, JsonNode?>? Args, JsonNode? Response, string? Error);

// Opérations simulées, par connecteur (Connector.Name) puis opération : premier cas dont les arguments correspondent
sealed class SimulatedConnectors(IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyList<ConnectorCase>>> cases) : IConnectorService
{
    public static readonly SimulatedConnectors Empty = new(new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyList<ConnectorCase>>>());

    public Task<JsonNode?> InvokeAsync(Connector connector, Operation operation, IReadOnlyDictionary<string, JsonNode?> args)
    {
        var match = cases.GetValueOrDefault(connector.Name)?.GetValueOrDefault(operation.Name)?.FirstOrDefault(c =>
            c.Args == null || c.Args.All(a => JsonNode.DeepEquals(a.Value, args.GetValueOrDefault(a.Key))));
        if (match == null)
            throw new RejectedException(T($"{connector.Name}.{operation.Name} : appel non simulé ({Describe(args)}), à déclarer dans tests/connectors"));
        if (match.Error != null) throw new RejectedException(match.Error);
        return Task.FromResult(match.Response?.DeepClone());
    }

    static string Describe(IReadOnlyDictionary<string, JsonNode?> args) =>
        args.Count == 0 ? T($"sans argument") : string.Join(", ", args.Select(a => $"{a.Key}: {a.Value?.ToJsonString() ?? T($"vide")}"));
}
