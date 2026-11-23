// Table intégrée annotation (jeu annotations) : les notes des lignes, comme Dataverse — le runtime canvas y lit et écrit
// les pièces jointes (colonne Attachments). Schéma fixe, hors .msapr : regard objectid vers chaque table connue
// (navigation objectid_<table>, cascade à la suppression de la ligne visée) ; isdocument et objecttypecode maintenus
// par le service (Api/Writes).
using System.Text.Json.Nodes;

namespace Dataworld.Schema;

static class Annotation
{
    public const string LogicalName = "annotation";

    // EntityMetadata de la table, regards vers les tables données (noms logiques)
    public static JsonObject Metadata(IEnumerable<string> targets)
    {
        JsonObject Column(string name, string type, bool writable = true) => new()
        {
            ["LogicalName"] = name,
            ["SchemaName"] = char.ToUpperInvariant(name[0]) + name[1..],
            ["AttributeType"] = type,
            ["IsValidForCreate"] = writable,
            ["IsValidForUpdate"] = writable,
        };
        var isdocument = Column("isdocument", "Boolean", false);
        isdocument["DefaultValue"] = false;
        return new JsonObject
        {
            ["LogicalName"] = LogicalName,
            ["SchemaName"] = "Annotation",
            ["EntitySetName"] = "annotations",
            ["PrimaryIdAttribute"] = "annotationid",
            ["PrimaryNameAttribute"] = "subject",
            ["DisplayName"] = new JsonObject { ["UserLocalizedLabel"] = new JsonObject { ["Label"] = "Note" } },
            ["Attributes"] = new JsonArray(
                Column("annotationid", "Uniqueidentifier", false),
                Column("subject", "String"),
                Column("filename", "String"),
                Column("mimetype", "String"),
                Column("documentbody", "Memo"),
                isdocument,
                Column("objectid", "Lookup", false),
                Column("objecttypecode", "EntityName", false),
                Column("createdon", "DateTime", false),
                Column("modifiedon", "DateTime", false),
                Column("versionnumber", "BigInt", false)),
            ["ManyToOneRelationships"] = new JsonArray([.. targets.Select(t => (JsonNode)new JsonObject
            {
                ["SchemaName"] = $"annotation_objectid_{t}",
                ["ReferencingEntity"] = LogicalName,
                ["ReferencingAttribute"] = "objectid",
                ["ReferencedEntity"] = t,
                ["ReferencingEntityNavigationPropertyName"] = $"objectid_{t}",
                ["CascadeConfiguration"] = new JsonObject { ["Delete"] = "Cascade" },
            })]),
        };
    }
}