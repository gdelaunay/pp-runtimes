// Tests en direct, ignorés sans l'URL Dataverse de leur environnement (session az, ou utilisateur d'application) :
// PP_CANVAS_ENV : tables de l'app Donnees (solution pptst_, ligne DATA-001) ; PP_CANVAS_CONNECTORS_ENV : connexions actives
// Office 365 Users et PP Runtime Test API (solution PPRuntimeTests)
namespace PpCanvas.Tests;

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
