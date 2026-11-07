// Schéma d'une table, lu dans son EntityMetadata (Schema/Metadata) : colonnes stockées et lookups
namespace DataWorld.Schema;

// Stockage SQLite : Text, Choices (valeurs séparées par des virgules), Date (yyyy-MM-dd) et DateTime (UTC, yyyy-MM-ddTHH:mm:ssZ)
// en TEXT ; Integer, Boolean (0 / 1) et Choice en INTEGER ; Decimal en REAL ; Guid et Lookup en BLOB(16)
enum Kind { Text, Integer, Decimal, Boolean, Date, DateTime, Guid, Lookup, Choice, Choices }

// Option d'un choix ; State : état d'une option de statuscode ; DefaultStatus : statut par défaut d'une option de statecode
sealed record Option(int Value, string Label, int? State = null, int? DefaultStatus = null);

// Computed : colonne calculée, cumul ou formule, jamais écrite (lue vide)
sealed record Attribute(string LogicalName, string SchemaName, string? Display, Kind Kind, bool ValidForCreate, bool ValidForUpdate,
    bool Computed = false, int? MaxLength = null, double? MinValue = null, double? MaxValue = null, int? Precision = null,
    IReadOnlyList<Option>? Options = null, bool? Default = null)
{
    // Nom dans la Web API : _x_value pour un lookup
    public string ODataName => Kind == Kind.Lookup ? $"_{LogicalName}_value" : LogicalName;
}

// Lookup (relation N-1) : propriété de navigation (@odata.bind), table visée, comportement à la suppression de la ligne visée
// (Cascade, RemoveLink, Restrict, NoCascade) ; ReferencedNavigation : propriété de la table visée vers ses lignes liées (1-N)
sealed record Relationship(string SchemaName, string Attribute, string Target, string Navigation, string Delete, string? ReferencedNavigation = null);

// Relation N-N : table d'intersection (Intersect) et, pour chaque table, sa colonne dans l'intersection et sa propriété de
// navigation vers les lignes de l'autre
sealed record ManyToMany(string SchemaName, string Intersect, string Entity1, string Attribute1, string? Navigation1,
    string Entity2, string Attribute2, string? Navigation2)
{
    // Côté de la table par sa propriété de navigation (null : pas ce côté) ; sans navigation, le premier côté de la table
    public ManyToManySide? Side(string table, string? navigation) =>
        Entity1 == table && (navigation == null || Navigation1 == navigation) ? new ManyToManySide(this, Attribute1, Entity2, Attribute2)
        : Entity2 == table && (navigation == null || Navigation2 == navigation) ? new ManyToManySide(this, Attribute2, Entity1, Attribute1)
        : null;
}

// Côté d'une relation N-N vu d'une table : sa colonne dans l'intersection, table et colonne de l'autre côté
sealed record ManyToManySide(ManyToMany Relationship, string Attribute, string Other, string OtherAttribute);

sealed record Table(string LogicalName, string SchemaName, string EntitySet, string PrimaryId, string? PrimaryName, string? Display,
    IReadOnlyList<Attribute> Attributes, IReadOnlyList<Relationship> Lookups, IReadOnlyList<ManyToMany> ManyToMany)
{
    public Attribute? Attribute(string logicalName) => Attributes.FirstOrDefault(a => a.LogicalName == logicalName);

    // Colonne désignée par son nom dans la Web API (_x_value pour un lookup)
    public Attribute? ByODataName(string name) => Attributes.FirstOrDefault(a => a.ODataName == name);

    public string ODataType => $"Microsoft.Dynamics.CRM.{LogicalName}";
}
