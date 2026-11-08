// Types du modèle (chaînes du catalogue des contrôles, colonnes Dataverse) → types Power Fx
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core;
using Microsoft.PowerFx.Core.Entities;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Core.Utils;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Typing;

static class Types
{
    // Type « inconnu » d'une propriété ou d'une colonne : UntypedObject (lisible, convertible explicitement)
    public static readonly FormulaType Opaque = FormulaType.UntypedObject;

    public static FormulaType Image => FormulaType.Build(DType.Image);

    // Type d'une propriété lisible (Self.X, Bouton1.X)
    public static FormulaType Property(string type, IReadOnlyDictionary<string, OptionSet> enums) => type switch
    {
        "Text" => FormulaType.String,
        "Number" => FormulaType.Number,
        "Boolean" => FormulaType.Boolean,
        "Color" => FormulaType.Color,
        "DateTime" => FormulaType.DateTime,
        "Date" => FormulaType.Date,
        "Image" or "PenImage" => Image,
        "Media" => FormulaType.Build(DType.Media),
        "Hyperlink" => FormulaType.Hyperlink,
        "Blob" => FormulaType.Blob,
        _ when type.StartsWith("Enum:") && enums.TryGetValue(type[5..], out var os) => os.FormulaType,
        "Enum:ErrorKind" => ErrorKindType,
        // Table d'une colonne (vocabulaire étendu localement pour App.SizeBreakpoints, que le catalogue ne type pas)
        _ when type.StartsWith("Table(") && type.EndsWith(")") && type[6..^1].Split(": ") is [var column, var field]
            => TableType.Empty().Add(column, Property(field, enums)),
        "Theme" => Theme(enums),
        _ => Opaque,
    };

    // Thème moderne (App.Theme, PowerAppsTheme) : nom, police, rampe de 16 couleurs et couleur du texte sur Primary (doc
    // Microsoft : « Use modern themes in canvas apps »)
    public static RecordType Theme(IReadOnlyDictionary<string, OptionSet> enums) => RecordType.Empty()
        .Add("Name", FormulaType.String)
        .Add("Font", enums.TryGetValue("Font", out var font) ? font.FormulaType : FormulaType.String)
        .Add("Colors", ThemeColors.Aggregate(RecordType.Empty(), (record, slot) => record.Add(slot.Name, FormulaType.Color)));

    // Valeurs fixes en attendant le vrai thème de l'app : rampe de marque par défaut de Fluent UI, police Segoe UI
    static readonly (string Name, string Hex)[] ThemeColors =
    [
        ("Darker70", "061724"), ("Darker60", "082338"), ("Darker50", "0a2e4a"), ("Darker40", "0c3b5e"), ("Darker30", "0e4775"),
        ("Darker20", "0f548c"), ("Darker10", "115ea3"), ("Primary", "0f6cbd"), ("Lighter10", "2886de"), ("Lighter20", "479ef5"),
        ("Lighter30", "62abf5"), ("Lighter40", "77b7f7"), ("Lighter50", "96c6fa"), ("Lighter60", "b4d6fa"), ("Lighter70", "cfe4fa"),
        ("Lighter80", "ebf3fc"), ("PrimaryForeground", "ffffff"),
    ];

    public static RecordValue ThemeValue(string name, IReadOnlyDictionary<string, OptionSet> enums)
    {
        var type = Theme(enums);
        FormulaValue font = enums.TryGetValue("Font", out var fonts) && fonts.TryGetValue(new DName("Segoe UI"), out var segoe)
            ? segoe : FormulaValue.New("Segoe UI");
        var colors = FormulaValue.NewRecordFromFields(ThemeColors.Select(c =>
            new NamedValue(c.Name, FormulaValue.New(System.Drawing.Color.FromArgb(Convert.ToInt32("ff" + c.Hex, 16))))));
        return FormulaValue.NewRecordFromFields(type, new NamedValue("Name", FormulaValue.New(name)), new NamedValue("Font", font),
            new NamedValue("Colors", colors));
    }

    // Enum du moteur (Form.ErrorKind, Errors(T).Error), absent du catalogue des contrôles
    public static readonly FormulaType ErrorKindType = new Engine(new PowerFxConfig()).Check("ErrorKind.None").ReturnType;

    // boolean : choix Oui/Non de Dataverse, utilisable comme booléen (Visible: =ThisItem.Actif, vérifié par compile_canvas)
    public static OptionSet MakeOptionSet(string name, IEnumerable<string> values, bool boolean = false)
    {
        var map = new Dictionary<string, string>();
        foreach (var v in values.Distinct())
            if (DName.IsValidDName(v)) map[v] = v;
        var names = DisplayNameUtility.MakeUnique(map);
        return boolean ? new BooleanOptionSet(name, names) : new OptionSet(name, names);
    }

    // Option set à valeurs booléennes, convertible en booléen (comme les choix Oui/Non dans Studio)
    sealed class BooleanOptionSet(string name, DisplayNameProvider names) : OptionSet(name, names), IExternalOptionSet
    {
        DKind IExternalOptionSet.BackingKind => DKind.Boolean;
        bool IExternalOptionSet.CanCoerceToBackingKind => true;
        bool IExternalOptionSet.CanCoerceFromBackingKind => true;
    }

    // Niveaux de lookups et de relations suivis (Tâche.Projet.Client.Nom : 2 niveaux). Types construits à l'avance :
    // les types paresseux font boucler Patch (PowerFx 1.8.1)
    const int LinkDepth = 4;

    // Tables typées (Dataverse, connecteurs tabulaires), noms d'affichage. Lookups et relations 1-N jusqu'à LinkDepth niveaux.
    // Lien vers une table absente de l'app ou polymorphe : record ou table vide (Studio refuse tout accès à ses champs)
    public static Dictionary<string, TableType> DataSources(IEnumerable<DataSource> sources, IReadOnlyDictionary<string, OptionSet> optionSets)
    {
        var cds = sources.Where(s => s.Columns != null).ToList();
        // Records de chaque table par profondeur, partagés : un niveau référence ceux du niveau inférieur
        Dictionary<string, RecordType>? linked = null;
        for (var depth = 0; depth <= LinkDepth; depth++)
        {
            var level = new Dictionary<string, RecordType>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in cds) level.TryAdd(s.LogicalName ?? s.Name, Record(s.Columns!, optionSets, linked));
            linked = level;
        }
        return cds.ToDictionary(s => s.Name, s => linked![s.LogicalName ?? s.Name].ToTable());
    }

    static RecordType Record(IReadOnlyList<Column> columns, IReadOnlyDictionary<string, OptionSet> optionSets, Dictionary<string, RecordType>? linked)
    {
        var record = RecordType.Empty();
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in columns)
        {
            FormulaType type = c.Type switch
            {
                "Text" => FormulaType.String,
                "Number" => FormulaType.Number,
                "Boolean" => FormulaType.Boolean,
                "DateTime" => FormulaType.DateTime,
                "Date" => FormulaType.Date,
                "Guid" => FormulaType.Guid,
                "Image" => RecordType.Empty().Add("Full", Image).Add("Value", Image),
                "File" => RecordType.Empty().Add("FileName", FormulaType.String).Add("Value", FormulaType.Hyperlink),
                "Choice" when c.OptionSet != null && optionSets.TryGetValue(c.OptionSet, out var os) => os.FormulaType,
                "Choices" when c.OptionSet != null && optionSets.TryGetValue(c.OptionSet, out var os) => TableType.Empty().Add("Value", os.FormulaType),
                "Record" when c.Fields != null => Record(c.Fields, optionSets, null),
                "Table" when c.Fields != null => Record(c.Fields, optionSets, null).ToTable(),
                // Dernier niveau : vide, que le niveau supérieur (plus détaillé) satisfait dans Patch, Set…
                "Lookup" when linked == null => RecordType.Empty(),
                "Relation" when linked == null => TableType.Empty(),
                "Lookup" => c.Targets is [var target] && linked!.TryGetValue(target, out var r) ? r : RecordType.Empty(),
                "Relation" => c.Targets is [var target] && linked!.TryGetValue(target, out var r) ? r.ToTable() : TableType.Empty(),
                _ => Opaque,
            };
            if (!DName.IsValidDName(c.Name) || !used.Add(c.Name)) continue;
            var display = c.Display != null && c.Display != c.Name && DName.IsValidDName(c.Display) && used.Add(c.Display) ? c.Display : null;
            record = record.Add(c.Name, type, display);
        }
        return record;
    }
}

