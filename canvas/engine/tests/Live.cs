// Tests en direct, ignorés sans l'URL Dataverse de leur environnement (session az, ou utilisateur d'application) :
// PP_CANVAS_ENV : tables de l'app Donnees (solution pptst_, ligne DATA-001) ; PP_CANVAS_CONNECTORS_ENV : connexions actives
// Office 365 Users et PP Runtime Test API (solution PPRuntimeTests)
using PpCanvas.Model;

namespace PpCanvas.Tests;

// Fixtures anonymisées (contoso) : jeu de données réel d'un connecteur tabulaire, d'après PP_CANVAS_SHAREPOINT_SITE (URL du
// site SharePoint ; son hôte sert aussi au classeur Excel) et PP_CANVAS_SQL_SERVER (hôte du serveur SQL)
static class LiveSource
{
    public static DataSource Real(DataSource source)
    {
        if (source.Tabular is not { } tabular) return source;
        var dataset = tabular.Dataset;
        if (Environment.GetEnvironmentVariable("PP_CANVAS_SHAREPOINT_SITE") is { } site)
            dataset = dataset.Replace("https://contoso.sharepoint.com/sites/SharepointSandbox", site).Replace("contoso.sharepoint.com", new Uri(site).Host);
        if (Environment.GetEnvironmentVariable("PP_CANVAS_SQL_SERVER") is { } server)
            dataset = dataset.Replace("contoso.database.windows.net", server);
        return source with { Tabular = tabular with { Dataset = dataset } };
    }
}

public sealed class LiveFactAttribute : FactAttribute
{
    public const string Tables = "PP_CANVAS_ENV";
    public const string Connectors = "PP_CANVAS_CONNECTORS_ENV";

    public static string? Url(string variable) => Environment.GetEnvironmentVariable(variable);

    public LiveFactAttribute(string variable = Tables)
    {
        if (Url(variable) == null) Skip = $"{variable} non défini";
    }
}
