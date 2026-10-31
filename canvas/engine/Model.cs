// Modèle d'app reçu de loader/model.mjs (voir ce module pour la construction)
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PpFx;

static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}

record AppModel(
    List<Element> Elements,
    Dictionary<string, List<string>>? Enums,
    List<DataSource>? DataSources,
    Dictionary<string, List<string>>? OptionSets,
    List<string>? BooleanOptionSets,
    bool PowerFxV1 = false,
    List<string>? Screens = null);

// App, écran ou contrôle. Props : propriétés lisibles (entrées et sorties) et leur type du catalogue
// (Text, Number, Boolean, Color, Enum:<nom>, Record, Table…). Control null : type inconnu ou non décrit (composant).
record Element(
    string Name,
    string Kind,
    string? Control,
    string? Parent,
    string? Screen,
    string? ItemScope,
    string? Items,
    Dictionary<string, string>? Props,
    List<Rule>? Rules,
    Dictionary<string, ComponentFunction?>? Functions,
    Dictionary<string, string>? Defaults = null);

// Defaults : formules par défaut du catalogue des propriétés sans formule (runtime seulement).
// Screens : ordre des écrans (_EditorState), le premier est l'écran de départ à défaut de App.StartScreen.

// Fonction d'un composant (Comp.Fn(x)) : type de retour et paramètres, tous obligatoires. Behavior : action ou événement
// (appel réservé aux propriétés d'action). Scope : appelable sur la définition (definition), les instances (instance) ou les deux (all).
record ComponentFunction(string Returns, List<Parameter> Params, bool Behavior = false, string Scope = "all");
record Parameter(string Name, string Type);

// Formule d'une propriété. Expected : type attendu (vide : non vérifié). Behavior : propriété d'action (OnSelect…).
// Params : paramètres en portée (corps d'une fonction de composant).
record Rule(string Id, string Property, string Text, bool Behavior, string? Expected, Dictionary<string, string>? Params = null);

// Source de données : table Dataverse typée (columns) ou source opaque (connecteur, Excel…)
record DataSource(string Name, string Kind, string? LogicalName, List<Column>? Columns);

// Type : Text, Number, Boolean, DateTime, Date, Guid, Image, File, Untyped, Lookup et Relation (Targets : tables liées),
// Choice / Choices (OptionSet)
record Column(string Name, string? Display, string Type, List<string>? Targets, string? OptionSet);

record Diagnostic(string Rule, int Start, int End, string Severity, string Code, string Message);

// Tests à exécuter (runtime) : propriétés globales de _app.yaml et suites de tests/*.yaml
record TestRun(AppModel App, Dictionary<string, string>? Properties, List<TestSuite> Suites);
record TestSuite(string Id, string Name, string? Description, List<TestCase> Cases);
record TestCase(string Id, string Name, string? Description, List<TestStep> Steps);
record TestStep(string? Description, string Formula);
