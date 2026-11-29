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
    public static FormulaType Media => FormulaType.Build(DType.Media);

    // Sortie Attachments du contrôle Attachments : une ligne par fichier
    public static readonly TableType AttachmentsType = TableType.Empty().Add("Name", FormulaType.String).Add("Value", FormulaType.String);

    // Sortie LastError des pièces jointes modernes (relevé : Message, Source, Kind 11 hors du nombre maximal)
    public static readonly RecordType AttachmentErrorType = RecordType.Empty()
        .Add("Message", FormulaType.String).Add("Source", FormulaType.String).Add("Kind", FormulaType.Number);

    // Sortie AvailableDevices d'une caméra : une ligne par caméra du navigateur (relevé : Name, libellé du périphérique, et
    // Id, son index — pas l'identifiant du navigateur)
    public static readonly TableType DevicesType = TableType.Empty().Add("Name", FormulaType.String).Add("Id", FormulaType.String);

    // Sortie Barcodes du lecteur de codes-barres : une ligne par code lu, Value (texte du code) et Type (doc Microsoft ; le
    // catalogue la déclare en Record)
    public static readonly TableType BarcodesType = TableType.Empty().Add("Value", FormulaType.String).Add("Type", FormulaType.String);

    // Colonne {Attachments} d'une table (relevé Studio, Dataverse) : une ligne par pièce jointe
    public static readonly TableType SourceAttachmentsType = TableType.Empty().Add("AbsoluteUri", FormulaType.String)
        .Add("DisplayName", FormulaType.String).Add("Id", FormulaType.String).Add("Value", FormulaType.String);

    // Type d'une propriété lisible (Self.X, Bouton1.X)
    public static FormulaType Property(string type, IReadOnlyDictionary<string, FormulaType> enums) => type switch
    {
        "Text" => FormulaType.String,
        "Number" => FormulaType.Number,
        "Boolean" => FormulaType.Boolean,
        "Color" => FormulaType.Color,
        "DateTime" => FormulaType.DateTime,
        "Date" => FormulaType.Date,
        "Image" or "PenImage" => Image,
        "Media" => Media,
        "Hyperlink" => FormulaType.Hyperlink,
        // Document du PDFViewer : nom de ressource (SamplePdf), URL ou data URI, comme un média ; FormulaType.Blob n'a pas de
        // valeur texte, la propriété ne se lirait pas (pdfDoc.Document)
        "Blob" => Media,
        // Police : le catalogue la déclare en énumération (les familles du menu) mais la valeur que porte le thème est une
        // liste CSS — relevé : App.Theme.Font rend « 'Segoe UI', 'Open Sans', sans-serif » — et Studio écrit justement cette
        // règle dans la propriété Font des contrôles classiques. Le type est donc le texte : le front reçoit une famille
        // CSS applicable telle quelle, et les membres du menu y entrent aussi (coercés en libellé, Execution.Runtime.Coerce)
        "Enum:Font" => FormulaType.String,
        // ErrorKind : type dédié (Types.ErrorKindType), avant la lookup des enums du moteur qui le contient aussi
        "Enum:ErrorKind" => ErrorKindType,
        _ when type.StartsWith("Enum:") && enums.TryGetValue(type[5..], out var enumType) => enumType,
        // Table d'une colonne (vocabulaire étendu localement pour App.SizeBreakpoints, que le catalogue ne type pas)
        _ when type.StartsWith("Table(") && type.EndsWith(")") && type[6..^1].Split(": ") is [var column, var field]
            => TableType.Empty().Add(column, Property(field, enums)),
        "Theme" => Theme(),
        _ => Opaque,
    };

    // Thème moderne (App.Theme) : nom, police et rampe de 16 teintes plus le texte sur Primary (doc Microsoft « Use modern
    // themes in canvas apps »). Les teintes viennent de la rampe de marque de l'app (Typing/BrandPalette), nommées d'après
    // les indices Fluent : Darker70…Darker10 = 10…70, Primary = 80, Lighter10…Lighter80 = 90…160 (docs/fr/support.md).
    public static RecordType Theme() => RecordType.Empty()
        .Add("Name", FormulaType.String)
        .Add("Font", FormulaType.String)
        .Add("Colors", ThemeSlots.Aggregate(RecordType.Empty(), (record, slot) => record.Add(slot, FormulaType.Color)));

    // Les 16 teintes dans l'ordre des indices de la rampe, puis le texte sur Primary
    static readonly string[] ThemeSlots =
    [
        "Darker70", "Darker60", "Darker50", "Darker40", "Darker30", "Darker20", "Darker10", "Primary",
        "Lighter10", "Lighter20", "Lighter30", "Lighter40", "Lighter50", "Lighter60", "Lighter70", "Lighter80",
        "PrimaryForeground",
    ];

    // Liste CSS du thème par défaut, relevée au player (l'archive ne la porte pas)
    const string DefaultFont = "'Segoe UI', 'Segoe UI Web (West European)', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', sans-serif";

    public static RecordValue ThemeValue(ModernTheme theme)
    {
        var ramp = BrandPalette.Ramp(theme);
        // Le texte sur Primary (l'indice 80 de la rampe) est blanc ou noir selon le contraste, et s'ajoute aux 16 teintes
        var colors = ThemeSlots.Zip([.. ramp, BrandPalette.Foreground(ramp[7])],
            (slot, hex) => new NamedValue(slot, FormulaValue.New(System.Drawing.Color.FromArgb(Convert.ToInt32("ff" + hex, 16)))));
        return FormulaValue.NewRecordFromFields(Theme(), new NamedValue("Name", FormulaValue.New(theme.Name)),
            new NamedValue("Font", FormulaValue.New(theme.Font ?? DefaultFont)),
            new NamedValue("Colors", FormulaValue.NewRecordFromFields(colors)));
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
                ColumnType.Text => FormulaType.String,
                ColumnType.Number => FormulaType.Number,
                ColumnType.Boolean => FormulaType.Boolean,
                ColumnType.DateTime => FormulaType.DateTime,
                ColumnType.Date => FormulaType.Date,
                ColumnType.Guid => FormulaType.Guid,
                ColumnType.Image => RecordType.Empty().Add("Full", Image).Add("Value", Image),
                ColumnType.File => RecordType.Empty().Add("FileName", FormulaType.String).Add("Value", FormulaType.Hyperlink),
                ColumnType.Choice => c.OptionSet != null && optionSets.TryGetValue(c.OptionSet, out var os) ? os.FormulaType : Opaque,
                ColumnType.Choices => c.OptionSet != null && optionSets.TryGetValue(c.OptionSet, out var os) ? TableType.Empty().Add("Value", os.FormulaType) : Opaque,
                ColumnType.Record => c.Fields != null ? Record(c.Fields, optionSets, null) : Opaque,
                ColumnType.Table => c.Fields != null ? Record(c.Fields, optionSets, null).ToTable() : Opaque,
                // Dernier niveau (linked null) : vide, que le niveau supérieur (plus détaillé) satisfait dans Patch, Set…
                ColumnType.Lookup => c.Targets is [var target] && linked?.TryGetValue(target, out var r) == true ? r : RecordType.Empty(),
                // Relation N-N : table de l'autre côté (comme une relation 1-N)
                ColumnType.Relation or ColumnType.ManyToMany =>
                    c.Targets is [var target] && linked?.TryGetValue(target, out var r) == true ? r.ToTable() : TableType.Empty(),
                ColumnType.Untyped => Opaque,
                ColumnType.Attachments => SourceAttachmentsType,
            };
            if (!DName.IsValidDName(c.Name) || !used.Add(c.Name)) continue;
            var display = c.Display != null && c.Display != c.Name && DName.IsValidDName(c.Display) && used.Add(c.Display) ? c.Display : null;
            record = record.Add(c.Name, type, display);
        }
        return record;
    }
}

