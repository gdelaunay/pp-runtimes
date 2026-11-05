// Modèle d'une canvas app chargée (Loading/AppLoader) : éléments et leurs formules, sources de données, enums.
// Types de propriétés et de colonnes : noms du catalogue (Text, Number, Boolean, Color, Enum:<nom>, Record, Table…),
// convertis en types Power Fx par Typing/Types.
namespace PpCanvas.Model;

// Screens : écrans dans l'ordre de Studio, le premier est l'écran de départ à défaut de App.StartScreen.
// Enums : valeurs des enums du catalogue des contrôles.
sealed record CanvasApp(
    IReadOnlyList<Element> Elements,
    IReadOnlyList<string> Screens,
    AppData Data,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Enums);

enum ElementKind { App, Screen, Component, Control }

// App, écran, définition de composant ou contrôle.
// Control : type du catalogue, CanvasComponent pour une instance de composant, null pour un type inconnu (opaque).
// Screen : écran (ou définition de composant) qui contient l'élément, lui-même pour un écran ; null pour l'App.
// ItemScope : galerie ou formulaire dont la ligne est en portée (ThisItem). Items : propriété qui fournit ses lignes.
// Props : propriétés lisibles (entrées et sorties) et leur type. Defaults : formules par défaut des propriétés sans formule
// (catalogue ; instance de composant : Default des entrées et des fonctions de l'instance). Functions : fonctions d'un
// composant (Comp.Fn(x)). Component : définition d'une instance de composant. OuterScope : galerie imbriquée, portée de
// ses Items (galerie ou formulaire qui l'englobe).
sealed record Element(
    string Name,
    ElementKind Kind,
    string? Control,
    string? Parent,
    string? Screen,
    string? ItemScope,
    string? Items,
    IReadOnlyDictionary<string, string> Props,
    IReadOnlyDictionary<string, Formula> Formulas,
    IReadOnlyDictionary<string, string> Defaults,
    IReadOnlyDictionary<string, ComponentFunction> Functions,
    string? Component = null,
    string? OuterScope = null)
{
    // Nom dans les formules
    public string Symbol => Kind == ElementKind.App ? "App" : Name;
}

// Formule d'une propriété, sans le '=' initial. Behavior : propriété d'action (OnSelect…).
// Params : paramètres en portée (corps d'une fonction de composant).
sealed record Formula(string Text, bool Behavior, IReadOnlyDictionary<string, string>? Params = null);

enum FunctionScope { All, Definition, Instance }

// Fonction d'un composant : type de retour et paramètres, tous obligatoires. Behavior : action ou événement (appel réservé
// aux propriétés d'action). Scope : appelable sur la définition, les instances ou les deux.
sealed record ComponentFunction(string Returns, IReadOnlyList<Parameter> Params, bool Behavior, FunctionScope Scope);

sealed record Parameter(string Name, string Type);

// Sources de données de l'app, connecteurs et choix Dataverse (nom dans les formules → libellés) ; OptionValues : valeur
// Dataverse → libellé, par choix ; BooleanOptionSets : choix Oui/Non
sealed record AppData(
    IReadOnlyList<DataSource> Sources,
    IReadOnlyList<Connector> Connectors,
    IReadOnlyDictionary<string, IReadOnlyList<string>> OptionSets,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> OptionValues,
    IReadOnlySet<string> BooleanOptionSets)
{
    public static readonly AppData Empty = new([], [], new Dictionary<string, IReadOnlyList<string>>(),
        new Dictionary<string, IReadOnlyDictionary<string, string>>(), new HashSet<string>());
}

// Table Dataverse typée (Columns) ou source opaque (Excel, thème… : Columns null). PrimaryKey et PrimaryName :
// noms logiques de la clé et du nom principal ; EntitySet : nom du jeu d'entités
sealed record DataSource(string Name, string? LogicalName, IReadOnlyList<Column>? Columns,
    string? PrimaryKey = null, string? PrimaryName = null, string? EntitySet = null);

// Type : Text, Number, Boolean, DateTime, Date, Guid, Image, File, Untyped, Lookup et Relation (Targets : tables liées),
// Choice et Choices (OptionSet : nom du choix). Logical : nom logique d'un lookup (Name : sa propriété de navigation).
// Required, MaxLength, MinValue, MaxValue : contraintes (DataSourceInfo, Validate, rejet à l'écriture) ; Required : colonne
// exigée de l'app (ApplicationRequired), pas celles que Dataverse remplit (SystemRequired : clé, propriétaire, état). Default : valeur par défaut
// (Defaults), booléen ou libellé d'un choix. Referencing : nom logique du lookup visé par une relation 1-N
// (ReferencingAttribute du .msapr). Navigation : propriété de navigation d'un lookup dans la Web API (@odata.bind)
sealed record Column(string Name, string? Display, string Type, IReadOnlyList<string>? Targets = null, string? OptionSet = null,
    string? Logical = null, bool Required = false, double? MaxLength = null, double? MinValue = null, double? MaxValue = null, object? Default = null,
    string? Referencing = null, string? Navigation = null)
{
    // Noms sous lesquels la colonne est désignée : formules, nom logique, nom d'affichage
    public IEnumerable<string> Names => new[] { Name, Logical, Display }.OfType<string>();
}
