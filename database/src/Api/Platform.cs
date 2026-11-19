// Données de la plateforme, déduites du schéma : WhoAmI, RetrieveCurrentOrganization, RetrieveTotalRecordCount, organisation (langue de base : la plus
// fréquente des libellés), RetrieveProvisionedLanguages (langues des libellés), solutions. Toute solution demandée par son nom
// (uniquename eq '…') existe : Dataworld n'a pas de solutions ; son éditeur porte le préfixe le plus fréquent des colonnes
// personnalisées et celui de leurs valeurs de choix.
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dataworld.OData;
using Dataworld.Schema;
using Dataworld.Storage;
using static Dataworld.Schema.Metadata;

namespace Dataworld.Api;

static class Platform
{
    // Utilisateur du service (propriétaire des lignes), organisation (aussi identifiant d'environnement), division
    public static readonly Guid User = new("d0d0d0d0-0000-4000-8000-000000000001");
    static readonly Guid Organization = new("d0d0d0d0-0000-4000-8000-000000000002");
    static readonly Guid BusinessUnit = new("d0d0d0d0-0000-4000-8000-000000000003");
    static readonly Guid Publisher = new("d0d0d0d0-0000-4000-8000-000000000004");

    // Réponse d'une ressource de la plateforme ; null si le chemin n'en est pas une
    public static JsonObject? Get(Database db, string path, IQueryCollection query, string url)
    {
        var (select, filter, expand) = ((string?)query["$select"], (string?)query["$filter"], (string?)query["$expand"]);
        switch (path)
        {
            case "WhoAmI" or "WhoAmI()":
                return new JsonObject
                {
                    ["@odata.context"] = $"{url}$metadata#Microsoft.Dynamics.CRM.WhoAmIResponse",
                    ["BusinessUnitId"] = BusinessUnit.ToString(), ["UserId"] = User.ToString(), ["OrganizationId"] = Organization.ToString(),
                };
            case var _ when path.StartsWith("RetrieveCurrentOrganization", StringComparison.Ordinal):
                return new JsonObject
                {
                    ["Detail"] = new JsonObject
                    {
                        ["OrganizationId"] = Organization.ToString(), ["FriendlyName"] = "Dataworld", ["UniqueName"] = "dataworld", ["UrlName"] = "dataworld",
                        ["EnvironmentId"] = Organization.ToString(), ["OrganizationVersion"] = "9.2", ["State"] = "Enabled",
                    },
                };
            // Décompte des tables nommées (EntityNames=["t1","t2"]) : exact, là où Dataverse rend celui de son cache ; table
            // inconnue absente de la réponse
            case var _ when path.StartsWith("RetrieveTotalRecordCount", StringComparison.Ordinal):
                var tables = Regex.Matches(Uri.UnescapeDataString(path), "\"([^\"]+)\"")
                    .Select(m => db.Table(m.Groups[1].Value)).OfType<Table>().ToList();
                return new JsonObject
                {
                    ["EntityRecordCountCollection"] = new JsonObject
                    {
                        ["Count"] = tables.Count, ["IsReadOnly"] = false,
                        ["Keys"] = new JsonArray([.. tables.Select(t => JsonValue.Create(t.LogicalName))]),
                        ["Values"] = new JsonArray([.. tables.Select(t =>
                        {
                            using var command = db.Command($"SELECT count(*) FROM {Database.Quote(t.LogicalName)}");
                            return JsonValue.Create((long)command.ExecuteScalar()!);
                        })]),
                    },
                };
            case "RetrieveProvisionedLanguages" or "RetrieveProvisionedLanguages()":
                return new JsonObject { ["RetrieveProvisionedLanguages"] = new JsonArray([.. Languages(db).Select(l => JsonValue.Create(l))]) };
            case "organizations":
                return Definitions.List($"{url}$metadata#organizations", [new JsonObject
                {
                    ["organizationid"] = Organization.ToString(), ["name"] = "Dataworld", ["languagecode"] = Languages(db).FirstOrDefault(1033),
                }], select, filter, expand);
            case "solutions":
                // Solutions demandées par leur nom dans le filtre
                var names = new List<string>();
                if (!string.IsNullOrWhiteSpace(filter)) Names(Filter.Parse(filter), names);
                var (prefix, optionPrefix) = Prefixes(db);
                var publisher = new JsonObject
                {
                    ["publisherid"] = Publisher.ToString(), ["uniquename"] = "dataworld", ["customizationprefix"] = prefix, ["customizationoptionvalueprefix"] = optionPrefix,
                };
                return Definitions.List($"{url}$metadata#solutions", [.. names.Distinct().Select(n => new JsonObject
                {
                    ["solutionid"] = new Guid(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(n))).ToString(),
                    ["uniquename"] = n, ["friendlyname"] = n, ["ismanaged"] = false, ["publisherid"] = publisher.DeepClone(),
                })], select, filter, expand);
        }
        return null;
    }

    static void Names(FilterNode node, List<string> names)
    {
        switch (node)
        {
            case Comparison { Property: "uniquename", Op: "eq", Value.Value: string name }: names.Add(name); break;
            case And and: Names(and.Left, names); Names(and.Right, names); break;
            case Or or: Names(or.Left, names); Names(or.Right, names); break;
        }
    }

    // Langues des libellés des tables et colonnes, la plus fréquente d'abord
    static List<int> Languages(Database db) =>
        [.. db.Tables.Select(t => db.Metadata(t.LogicalName)!)
            .SelectMany(m => new[] { m["DisplayName"] }.Concat(Array(m["Attributes"]).Select(a => a?["DisplayName"])))
            .SelectMany(l => Array(l?["LocalizedLabels"]))
            .Select(l => Number(l?["LanguageCode"])).OfType<double>()
            .GroupBy(c => (int)c).OrderByDescending(g => g.Count()).Select(g => g.Key)];

    // Préfixe le plus fréquent des colonnes personnalisées, et celui de leurs valeurs de choix (valeur / 10 000)
    static (string Prefix, int OptionPrefix) Prefixes(Database db)
    {
        var custom = db.Tables.SelectMany(t => Array(db.Metadata(t.LogicalName)!["Attributes"])).OfType<JsonObject>()
            .Where(a => a["IsCustomAttribute"]?.GetValue<bool>() == true).ToList();
        var prefix = custom.Select(a => Str(a["LogicalName"])).Where(n => n?.Contains('_') == true).GroupBy(n => n![..n!.IndexOf('_')])
            .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault("new");
        var optionPrefix = custom.SelectMany(a => Array(a["OptionSet"]?["Options"])).Select(o => Number(o?["Value"])).OfType<double>()
            .Where(v => v >= 10000).GroupBy(v => (int)(v / 10000)).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault(10000);
        return (prefix, optionPrefix);
    }
}
