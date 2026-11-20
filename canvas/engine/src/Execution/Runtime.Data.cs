// Tables typées (Dataverse, connecteurs tabulaires) : lignes de leur source (Data/ITableStore ; en mémoire : données de test de
// RunContext.Data, rechargées à chaque Reset), typées d'après la table d'AppTypes (choix, lookups, relations 1-N, colonnes
// record ou table) et gardées en cache. Lookups et relations lus dans l'état courant de la table liée (un Patch de la ligne
// visée s'y voit). Ligne retrouvée par sa clé primaire (Patch, Remove, formulaires), sinon par ses champs de valeur simple ;
// clé générée par la source à l'ajout ; ligne introuvable : écrite comme le fait Dataverse (upsert, recréée avec sa clé).
// Relate / Unrelate : lookup de la ligne visée mis à la ligne de la relation, ou vidé. Contraintes des colonnes : Validate ;
// à l'écriture, texte plus long que la longueur maximale de la colonne rejeté, et Update sans une colonne requise.
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.Binding;
using Microsoft.PowerFx.Core.Binding.BindInfo;
using Microsoft.PowerFx.Core.Entities;
using Microsoft.PowerFx.Core.IR;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    DataSource? Source(string? name) => _app.Data.Sources.FirstOrDefault(s => s.Name == name && s.Columns != null);
    // Suivi des associations N-N en mémoire (partagé entre les MemoryStore de l'app ; peuplé des données de test à Reset)
    Associations _associations = new();

    // Source des lignes d'une table de l'app (son store), ou null si elle n'en a pas (copie détachée)
    ITableStore? StoreOf(DataSource table) =>
        _types.Globals.TryLookupSlot(table.Name, out var slot) && _globalValues.Get(slot) is SourceTable t ? t.Store : null;

    DataSource? SourceOf(string logicalName) =>
        _app.Data.Sources.FirstOrDefault(s => s.Columns != null && string.Equals(s.LogicalName, logicalName, StringComparison.OrdinalIgnoreCase));

    // Table sans clé primaire : sans source, écritures dans le cache seulement. Ses lignes viennent du contexte (données de
    // test), à défaut des données d'exemple que l'app porte (StaticDataSourceInfo du .msapp).
    TableValue DataTable(string name, TableType type)
    {
        var record = type.ToRecord();
        var source = Source(name);
        if (source?.PrimaryKey is not { } key || !record.FieldNames.Contains(key))
            return new SourceTable(this, "v:" + name, source, record,
                source?.Columns == null ? [] : Values(name).Select(row => Row(source, row, record)), null);
        var store = _context.Store?.Invoke(source)
            ?? new MemoryStore(source, Values(name), ((GuidValue)User().GetField("EntraObjectId")).Value, _associations, _app.Data.OptionValues);
        return new SourceTable(this, "v:" + name, source, record, store.Read(_app.Data.RowLimit).Select(row => Row(source, row, record)), store);
    }

    // Lignes de départ d'une table de l'app : celles du contexte, sinon celles de l'app, sinon aucune
    IReadOnlyList<IReadOnlyDictionary<string, object>> Values(string name) =>
        _context.Data.GetValueOrDefault(name) ?? _app.Data.Sample?.GetValueOrDefault(name) ?? [];

    // Valeur rangée dans une variable (Set, UpdateContext ; atom : celui de la variable) : une table Dataverse y est une copie
    // détachée de sa source, une collection une copie, dont les écritures invalident la variable
    FormulaValue Stored(FormulaValue value, string atom) => value switch
    {
        SourceTable table => table.Detach(atom),
        Collection collection => collection.Copy(atom),
        _ => value,
    };

    // Defaults(T) : record de la forme de T, valeurs par défaut des colonnes d'après le .msapr, vide sinon (clé générée à l'ajout)
    RecordValue Defaults(FormulaValue table, RecordType type)
    {
        if (Source(SourceName(table)) is not { } source)
            return FormulaValue.NewRecordFromFields(type, type.FieldNames.Select(n => new NamedValue(n, EmptyOf(type.GetFieldType(n)))));
        return Row(source, source.Columns!.Where(c => c.Default != null).ToDictionary(c => c.Name, c => c.Default!), type);
    }

    // Colonne et ligne de chaque écriture rejetée (Errors : Column, Record), attachées à son erreur et relevées par __Track
    readonly ConditionalWeakTable<ExpressionError, Rejection> _rejections = new();

    sealed record Rejection(string? Column, RecordValue? Record);

    // Écritures dans les tables de l'app (ajout, modification, suppression, Refresh) : une valeur de Items neuve sans écriture
    // depuis est une nouvelle requête (pagination, sélection disparue)
    int _writes;
    // Opérations d'écriture logiques, par source (atom) : ajouts/suppressions/modifications/Refresh, collections comprises.
    // Comptées par appel de fonction, pas par ligne — un ClearCollect (Clear puis N Append) compte pour une seule opération,
    // les Append ne sont pas comptés. Le nombre d'opérations sur la source d'une galerie depuis la dernière lecture de sa
    // sélection décide du sort de cette sélection (support.md#galeries : Remove seul ≠ Remove accompagné d'une autre écriture
    // dans la même action).
    readonly Dictionary<string, int> _ops = new(StringComparer.Ordinal);

    void Written(string atom)
    {
        _writes++;
        Invalidate(atom);
    }

    // Suppression/Modification/Refresh d'une table : une écriture de plus sur cette source
    void Logged(string atom)
    {
        _ops[atom] = _ops.GetValueOrDefault(atom) + 1;
        Written(atom);
    }

    internal void CollectionOp(string atom)
    {
        _ops[atom] = _ops.GetValueOrDefault(atom) + 1;
        Invalidate(atom);
    }

    ErrorValue Rejected(ErrorKind kind, string message, string? column, RecordValue? record) => Rejected([(kind, message, column)], record);

    // Erreurs d'une même écriture (Update : une par colonne requise manquante)
    ErrorValue Rejected(IEnumerable<(ErrorKind Kind, string Message, string? Column)> errors, RecordValue? record)
    {
        var list = errors.Select(e =>
        {
            var error = new ExpressionError { Kind = e.Kind, Message = e.Message };
            _rejections.AddOrUpdate(error, new Rejection(e.Column, record));
            return error;
        }).ToList();
        return FormulaValue.NewError(list, FormulaType.Blank);
    }

    // Écriture rejetée comme par la source (ErrorKind.ConstraintViolated, Column renseignée) : texte plus long que la longueur
    // maximale de la colonne (message de Dataverse ou du connecteur tabulaire, vérifié dans Power Apps), nombre hors de
    // MinValue…MaxValue (message de Validate : celui de la source n'est pas relevé). Une collection ne vérifie rien (relevé)
    ErrorValue? Reject(DataSource? source, RecordValue changes, RecordValue? row)
    {
        foreach (var column in source?.Columns ?? [])
        {
            if (!changes.Type.FieldNames.Contains(column.Name)) continue;
            var value = changes.GetField(column.Name);
            if (TooLong(column, value) is { } message)
                return Rejected(ErrorKind.ConstraintViolated,
                    source!.Tabular == null ? message : $"La valeur ne peut pas compter plus de {Number(column.MaxLength)} caractères",
                    ApiName(column), row ?? changes);
            if (OutOfRange(column, value) is { } range) return Rejected(ErrorKind.ConstraintViolated, range, ApiName(column), row ?? changes);
        }
        return null;
    }

    // Ajout dans la table d'un connecteur tabulaire : chaque colonne requise vide est rejetée (ErrorKind.MissingRequired), même si
    // la source a une valeur par défaut (SQL Server : NOT NULL DEFAULT, vérifié dans Power Apps)
    ErrorValue? RejectIncomplete(DataSource source, RecordValue record, RecordValue row)
    {
        var missing = source.Columns!.Where(c => c.Required && !c.ReadOnly && Value(record, c) is null or BlankValue).ToList();
        return missing.Count == 0 ? null : Rejected(missing.Select(c => (ErrorKind.MissingRequired, Required(c), (string?)c.Name)), row);
    }

    // Update : la ligne est remplacée en entier, chaque colonne requise vide est rejetée (ErrorKind.MissingRequired, propriétaire
    // compris), et la clé l'est toujours : vide, requise ; renseignée, générée par Dataverse (ErrorKind.GeneratedValue). Un Update
    // échoue donc toujours sur une table Dataverse (vérifié dans Power Apps)
    ErrorValue? RejectMissing(DataSource source, RecordValue record, RecordValue row)
    {
        var errors = source.Columns!.Select(c => (Column: c, Value: Value(record, c)))
            .Select(x => x.Column.Name == source.PrimaryKey && x.Value is not (null or BlankValue)
                ? (ErrorKind.GeneratedValue, $"La colonne « {x.Column.Name} » est générée par le serveur et ne peut pas être spécifiée.", (string?)x.Column.Name)
                : x.Column.Required && x.Value is null or BlankValue ? (ErrorKind.MissingRequired, Required(x.Column), ApiName(x.Column))
                : default)
            .Where(e => e.Item2 != null).ToList();
        return errors.Count == 0 ? null : Rejected(errors!, row);
    }

    // Validate(T, "colonne", valeur) : message de la première contrainte de la colonne que la valeur enfreint, vide sinon ; colonne
    // désignée par son nom logique. Validate(T, ligne, changements) : de même pour chaque colonne des changements, dans l'ordre
    // écrit (littéral, variable ou formule : relevé), les autres ne sont pas vérifiées (vérifié dans Power
    // Apps). Ligne Dataverse existante : Studio répond toujours « Le champ « Id » est obligatoire. » (colonne interne
    // {Attachments}, relevé). Toujours vide sur une collection (doc Microsoft : Validate)
    FormulaValue Validate(FormulaValue table, string column, FormulaValue value) =>
        Message(Source(SourceName(table))?.Columns!.FirstOrDefault(c => c.Name == column || c.Logical == column) is { } c ? Violation(c, value) : null);

    FormulaValue Validate(FormulaValue table, FormulaValue row, RecordValue changes, IReadOnlyList<string> order) =>
        Message(Source(SourceName(table)) is not { } source ? null
            : source.Tabular == null && row is RecordValue existing && KeyOf(existing, source.PrimaryKey) != null ? T($"Le champ « {"Id"} » est obligatoire.")
            : order.Select(name => source.Columns!.FirstOrDefault(c => c.Name == name) is { } c ? Violation(c, changes.GetField(name)) : null)
                .FirstOrDefault(m => m != null));

    // Champ de la colonne sous l'un de ses noms (record écrit avec les noms d'affichage : {Nom: …}) ; null s'il est absent
    static FormulaValue? Value(RecordValue? record, Column column) =>
        record != null && column.Names.FirstOrDefault(record.Type.FieldNames.Contains) is { } name ? record.GetField(name) : null;

    static FormulaValue Message(string? message) => message == null ? FormulaValue.NewBlank(FormulaType.String) : FormulaValue.New(message);

    // Contraintes du .msapr, dans l'ordre : Required (valeur vide ; "" n'est pas vide), MaxLength, MinValue et MaxValue. Messages
    // de Power Apps dans la langue de la session (relevés en français et en anglais)
    static string? Violation(Column column, FormulaValue value)
    {
        if (value is BlankValue) return column.Required ? Required(column) : null;
        return TooLong(column, value) ?? OutOfRange(column, value);
    }

    static string? OutOfRange(Column column, FormulaValue value)
    {
        var number = value switch { NumberValue n => n.Value, DecimalValue d => (double)d.Value, _ => (double?)null };
        return number < column.MinValue || number > column.MaxValue
            ? T($"La valeur doit être de {Number(column.MinValue)} à {Number(column.MaxValue)}")
            : null;
    }

    static string Required(Column column) => T($"Le champ « {ApiName(column)} » est obligatoire.");

    static string? TooLong(Column column, FormulaValue value) =>
        column.MaxLength is { } max && value is StringValue text && text.Value.Length > max
            ? T($"La longueur doit être comprise entre 0 et {Number(max)}")
            : null;

    static string? Number(double? n) => n?.ToString(CultureInfo.CurrentUICulture);

    // Échec d'une fonction d'écriture, préfixe de Power Apps : « Erreur réseau lors de l’utilisation de la fonction Patch : … »
    static string NetworkError(string function, string message) => T($"Erreur réseau lors de l’utilisation de la fonction {function} : {message}");

    // Nom de la colonne dans la Web API, celui des messages de Dataverse et d'Errors : _ownerid_value pour un lookup
    static string ApiName(Column column) => column.Type == ColumnType.Lookup ? $"_{column.Logical ?? column.Name}_value" : column.Name;

    // Record vers une ligne de la source (format de Data/ITableStore) : colonnes stockées présentes dans le record, vide en null
    Dictionary<string, object?> Raw(DataSource source, RecordValue record) =>
        Raw(source.Columns!, record);

    Dictionary<string, object?> Raw(IEnumerable<Column> columns, RecordValue record) =>
        columns.Where(Written)
            .Where(c => record.Type.FieldNames.Contains(c.Name))
            .ToDictionary(c => c.Name, c => Raw(c, record.GetField(c.Name)), StringComparer.Ordinal);

    // Colonne écrite dans la source ; lookup vers plusieurs tables (propriétaire) : jamais écrit ; relations : par Relate
    static bool Written(Column column) => column.Type switch
    {
        ColumnType.Text or ColumnType.Number or ColumnType.Boolean or ColumnType.Guid or ColumnType.Date or ColumnType.DateTime
            or ColumnType.Choice or ColumnType.Choices or ColumnType.Record or ColumnType.Table => true,
        ColumnType.Lookup => column.Targets is [_],
        ColumnType.Image or ColumnType.File or ColumnType.Untyped or ColumnType.Relation or ColumnType.ManyToMany or ColumnType.Attachments => false,
    };

    object? Raw(Column column, FormulaValue value) => (column.Type, value) switch
    {
        (_, BlankValue) => null,
        (ColumnType.Text, StringValue s) => s.Value,
        (ColumnType.Number, NumberValue n) => n.Value,
        (ColumnType.Number, DecimalValue d) => (double)d.Value,
        (ColumnType.Boolean, BooleanValue b) => b.Value,
        (ColumnType.Guid, GuidValue g) => g.Value,
        (ColumnType.Date, DateValue d) => d.Value,
        (ColumnType.DateTime, DateTimeValue d) => d.Value,
        (ColumnType.Choice, OptionSetValue o) => o.Option,
        (ColumnType.Choices, TableValue t) => Rows(t).Select(r => r.GetField("Value")).OfType<OptionSetValue>().Select(o => o.Option).ToList(),
        // Record (choix, personne de SharePoint) : ses champs renseignés ; Table (choix, personnes multiples) : de même par ligne
        (ColumnType.Record, RecordValue r) when column.Fields != null => RawFields(column.Fields, r),
        (ColumnType.Table, TableValue t) when column.Fields != null => Rows(t).Select(r => RawFields(column.Fields, r)).ToList(),
        (ColumnType.Lookup, RecordValue r) when column.Targets is [var t] && SourceOf(t)?.PrimaryKey is { } key
            && r.Type.FieldNames.Contains(key) && r.GetField(key) is GuidValue id => id.Value,
        _ => throw new InvalidOperationException(T($"{column.Display ?? column.Name} : valeur non enregistrable ({value.Type})")),
    };

    Dictionary<string, object> RawFields(IEnumerable<Column> fields, RecordValue record) =>
        Raw(fields, record).Where(f => f.Value != null).ToDictionary(f => f.Key, f => f.Value!, StringComparer.Ordinal);

    // Lookups et relations : lignes liées lues au type du champ, dont la profondeur est bornée (Types.LinkDepth)
    RecordValue Row(DataSource source, IReadOnlyDictionary<string, object> row, RecordType type) =>
        FormulaValue.NewRecordFromFields(type, type.FieldNames.Select(n => new NamedValue(n, Field(source, row, n, type.GetFieldType(n)))));

    FormulaValue Field(DataSource source, IReadOnlyDictionary<string, object> row, string name, FormulaType type)
    {
        var column = source.Columns!.FirstOrDefault(c => c.Name == name);
        // Relation 1-N : lignes de la table liée dont un lookup vise cette ligne
        if (column?.Type == ColumnType.Relation)
            return type is TableType related && column.Targets is [var t] && SourceOf(t) is { } target
                && row.GetValueOrDefault(source.PrimaryKey ?? "") is Guid key
                ? new RelatedTable(this, source, target, key, related.ToRecord(), column.Referencing)
                : EmptyOf(type);
        // Relation N-N : lignes de l'autre table associées à cette ligne (navigation côté source)
        if (column?.Type == ColumnType.ManyToMany)
            return type is TableType many && column.Targets is [var otherName] && SourceOf(otherName) is { } linked
                && row.GetValueOrDefault(source.PrimaryKey ?? "") is Guid rowKey
                ? new RelatedManyTable(this, source, linked, rowKey, many.ToRecord(), column.Name)
                : EmptyOf(type);
        // Pièces jointes : lues dans la source à la demande
        if (column?.Type == ColumnType.Attachments)
            return type is TableType attachments && source.PrimaryKey is { } pk && row.TryGetValue(pk, out var rowKey)
                ? new AttachmentTable(this, source, rowKey, attachments.ToRecord())
                : EmptyOf(type);
        // Image gardée par la source : Value (miniature) et Full (format réel) en URL, téléchargées à la demande
        if (column?.Type == ColumnType.Image &&row.TryGetValue(name, out var cell) && cell is SourceImage image
            && source.PrimaryKey is { } primary && row.TryGetValue(primary, out var imageKey))
            return SourceImageRecord(source, imageKey, column.Name, image, type);
        return column != null && row.TryGetValue(name, out var value) ? Value(column, value, type) : EmptyOf(type);
    }

    // Valeur d'une colonne au format de Data/ITableStore → valeur du type demandé
    // Record d'une colonne record, ou d'une ligne d'une colonne table, de ses champs au format de Data/ITableStore
    RecordValue Fields(IReadOnlyList<Column> columns, IReadOnlyDictionary<string, object> fields, RecordType record) =>
        FormulaValue.NewRecordFromFields(record, record.FieldNames.Select(n => new NamedValue(n,
            columns.FirstOrDefault(f => f.Name == n) is { } field && fields.TryGetValue(n, out var v) ? Value(field, v, record.GetFieldType(n)) : EmptyOf(record.GetFieldType(n)))));

    FormulaValue Value(Column column, object value, FormulaType type)
    {
        switch (column.Type, value)
        {
            case (ColumnType.Lookup, Guid id) when type is RecordType linked && column.Targets is [var t] && SourceOf(t) is { PrimaryKey: not null } target:
                return new LinkedRecord(this, target, id, linked);
            // Table visée absente de l'app, ou plusieurs (propriétaire : utilisateur ou équipe) : lookup renseigné, sans champs lus
            case (ColumnType.Lookup, Guid) when type is RecordType linked:
                return FormulaValue.NewRecordFromFields(linked, linked.FieldNames.Select(n => new NamedValue(n, EmptyOf(linked.GetFieldType(n)))));
            case (ColumnType.Choice, string label) when type is OptionSetValueType os && os.TryGetValue(label, out var option):
                return option;
            case (ColumnType.Choices, IEnumerable<string> labels) when type is TableType choices && choices.ToRecord().GetFieldType("Value") is OptionSetValueType os:
                return FormulaValue.NewTable(choices.ToRecord(), labels
                    .Select(l => os.TryGetValue(l, out var o) ? o : null).OfType<OptionSetValue>()
                    .Select(o => FormulaValue.NewRecordFromFields(choices.ToRecord(), new NamedValue("Value", o))));
            case (ColumnType.Record, IReadOnlyDictionary<string, object> fields) when type is RecordType record && column.Fields != null:
                return Fields(column.Fields, fields, record);
            case (ColumnType.Table, IEnumerable<IReadOnlyDictionary<string, object>> rows) when type is TableType table && column.Fields != null:
                return FormulaValue.NewTable(table.ToRecord(), rows.Select(r => Fields(column.Fields, r, table.ToRecord())));
            case (ColumnType.Text, string text):
                return FormulaValue.New(text);
            case (ColumnType.Number, double number):
                return FormulaValue.New(number);
            case (ColumnType.Boolean, bool boolean):
                return FormulaValue.New(boolean);
            case (ColumnType.Guid, Guid guid):
                return FormulaValue.New(guid);
            case (ColumnType.Date, DateTime date):
                return FormulaValue.NewDateOnly(date.Date);
            case (ColumnType.DateTime, DateTime dateTime):
                return FormulaValue.New(dateTime);
            // Date illisible d'une source tabulaire (cellule Excel d'un autre format) : en erreur, message du connecteur (relevé)
            case (ColumnType.Date or ColumnType.DateTime, string unreadable):
                return FormulaValue.NewError(new ExpressionError { Message = T($"Valeur attendue « {unreadable} » pour être un format « date-heure » RFC 3339 valide. Format(s) ISO 8601 autorisé(s) : 'YYYY-MM-DDThh:mm:ssZ', 'YYYY-MM-DDThh:mm:ss±hh:mm', 'YYYY-MM-DDThh:mm:ss'."), Kind = ErrorKind.InvalidArgument }, type);
            // Colonne image : record {Full, Value} ; texte (URL, data URI, nom de média) tel quel, octets en data URI
            case (ColumnType.Image, string image):
                return ImageRecord(image, type);
            case (ColumnType.Image, byte[] bytes):
                return ImageRecord(ImageInfo.DataUri(bytes), type);
        }
        return EmptyOf(type);
    }

    // Image d'un enregistrement dont la valeur porte l'image (données en mémoire : URL, data URI, nom de média) : la même
    // image dans les deux champs
    static FormulaValue ImageRecord(string image, FormulaType type) => ImageRecord(image, image, type);

    // Valeur texte typée Image (le moteur rend les images en URL/data URI) : le ctor interne de StringValue porte le type du
    // champ, exigé par InMemoryRecordValue
    static FormulaValue ImageRecord(string thumbnail, string full, FormulaType type)
    {
        if (type is not RecordType record) return FormulaValue.New(full);
        var fieldType = record.GetFieldType("Value");
        return FormulaValue.NewRecordFromFields(record,
            new NamedValue("Full", new StringValue(IRContext.NotInSource(fieldType), full)),
            new NamedValue("Value", new StringValue(IRContext.NotInSource(fieldType), thumbnail)));
    }

    // Lignes actuelles d'une table
    IEnumerable<RecordValue> CurrentRows(DataSource table)
    {
        Track("v:" + table.Name);
        return _types.Globals.TryLookupSlot(table.Name, out var slot) && _globalValues.Get(slot) is TableValue t ? Rows(t) : [];
    }

    static bool HasKey(RecordValue row, string? key, Guid id) =>
        key != null && row.Type.FieldNames.Contains(key) && row.GetField(key) is GuidValue g && g.Value == id;

    // Clé d'une ligne au format de Data/ITableStore (Guid, double, texte) ; null si le record n'en a pas
    static object? KeyOf(RecordValue row, string? key) =>
        key != null && row.Type.FieldNames.Contains(key) ? row.GetField(key) switch
        {
            GuidValue g => g.Value,
            NumberValue n => n.Value,
            DecimalValue d => (double)d.Value,
            // Clé texte : colonne choisie d'un tableau Excel
            StringValue { Value.Length: > 0 } s => s.Value,
            _ => null,
        } : null;

    static FormulaValue EmptyOf(FormulaType type) => type is TableType t ? FormulaValue.NewTable(t.ToRecord()) : FormulaValue.NewBlank(type);

    // Lookup : ligne visée lue à chaque accès ; sa clé seule si la ligne a été supprimée
    sealed class LinkedRecord(Runtime runtime, DataSource target, Guid id, RecordType type) : RecordValue(type)
    {
        public override bool TryGetField(FormulaType fieldType, string fieldName, out FormulaValue result)
        {
            if (fieldName == target.PrimaryKey)
            {
                result = FormulaValue.New(id);
                return true;
            }
            var row = runtime.CurrentRows(target).FirstOrDefault(r => HasKey(r, target.PrimaryKey, id));
            result = row != null && row.Type.FieldNames.Contains(fieldName) ? runtime.Lazy(row.GetField(fieldName), fieldType) : EmptyOf(fieldType);
            return true;
        }

        public override object ToObject() => id;
    }

    // Valeur liée ramenée au type demandé à la lecture de chaque champ : une conversion immédiate suivrait sans fin les lookups et
    // les relations (projet → tâches → projet…), la profondeur ne décroît qu'au fil des lectures
    FormulaValue Lazy(FormulaValue value, FormulaType type) => (value, type) switch
    {
        _ when value.Type == type => value,
        (RecordValue r, RecordType rt) => new RecordView(this, r, rt),
        (RelatedTable t, TableType tt) => t.As(tt.ToRecord()),
        (RelatedManyTable t, TableType tt) => t.As(tt.ToRecord()),
        _ => Coerce(value, type),
    };

    sealed class RecordView(Runtime runtime, RecordValue inner, RecordType type) : RecordValue(type)
    {
        public override bool TryGetField(FormulaType fieldType, string fieldName, out FormulaValue result)
        {
            result = inner.Type.FieldNames.Contains(fieldName) ? runtime.Lazy(inner.GetField(fieldName), fieldType) : EmptyOf(fieldType);
            return true;
        }

        // Comparaison (Same) : celle de la ligne d'origine ; parcourir les champs suivrait les relations sans fin
        public override object ToObject() => inner.ToObject();
    }

    // Relation 1-N : lignes actuelles de la table liée dont le lookup de la relation vise la ligne
    sealed class RelatedTable(Runtime runtime, DataSource source, DataSource target, Guid id, RecordType type, string? referencing) : TableValue(type)
    {
        // Table parente, table liée et clé de la ligne visée (Relate / Unrelate)
        public DataSource Source => source;
        public DataSource Target => target;
        public Guid Id => id;

        // Lookup de la table liée visé par la relation (ReferencingAttribute du .msapr)
        public string? Lookup { get; } = target.Columns!.FirstOrDefault(c => c.Type == ColumnType.Lookup
            && string.Equals(c.Logical ?? c.Name, referencing, StringComparison.OrdinalIgnoreCase))?.Name;

        public override IEnumerable<DValue<RecordValue>> Rows => Lookup is { } lookup
            ? runtime.CurrentRows(target)
                .Where(r => r.Type.FieldNames.Contains(lookup) && r.GetField(lookup) is RecordValue linked && HasKey(linked, source.PrimaryKey, id))
                .Select(r => DValue<RecordValue>.Of(r.Type == Type.ToRecord() ? r : new RecordView(runtime, r, Type.ToRecord())))
                .ToList()
            : [];

        public RelatedTable As(RecordType type) => new(runtime, source, target, id, type, referencing);
    }

    // Relation N-N : lignes actuelles de la table liée associées à la ligne par le rapport (navigation du côté source). Comme la
    // relation 1-N, lecture paresseuse dans l'état courant de la table liée ; les clés liées viennent de la source (store : suivi en
    // mémoire, ou serveur en direct), non d'un lookup dans le cache.
    sealed class RelatedManyTable(Runtime runtime, DataSource source, DataSource target, Guid id, RecordType type, string navigation)
        : TableValue(type)
    {
        public DataSource Source => source;
        public DataSource Target => target;
        public Guid Id => id;
        public string Navigation => navigation;

        public override IEnumerable<DValue<RecordValue>> Rows
        {
            get
            {
                if (runtime.StoreOf(source) is not { } store) return [];
                var linked = store.RelatedKeys(navigation, id, runtime._app.Data.RowLimit);
                if (linked.Count == 0) return [];
                return runtime.CurrentRows(target)
                    .Where(r => Runtime.KeyOf(r, target.PrimaryKey) is { } k && linked.Contains(k))
                    .Select(r => DValue<RecordValue>.Of(r.Type == Type.ToRecord() ? r : new RecordView(runtime, r, Type.ToRecord())))
                    .ToList();
            }
        }

        public RelatedManyTable As(RecordType type) => new(runtime, source, target, id, type, navigation);
    }

    // Table typée : lignes de sa source gardées en cache, comme Power Apps entre deux Refresh ; une écriture est faite dans la
    // source, puis dans le cache. Ligne retrouvée par sa clé primaire, sinon par ses champs de valeur simple : la comparaison du
    // moteur, champ à champ, refuse les colonnes Dataverse (image, fichier, relations…). Le moteur copie la table avant chaque
    // modification et range la copie dans sa variable : la copie garde la source. Sans source (copie détachée, table sans clé) :
    // écritures dans le cache seulement, clé générée à l'ajout. Toute écriture invalide la variable (atom, Runtime.Recalc).
    sealed class SourceTable(Runtime runtime, string atom, DataSource? source, RecordType type, IEnumerable<RecordValue> rows, ITableStore? store)
        : InMemoryTableValue(IRContext.NotInSource(type.ToTable()), rows.Select(DValue<RecordValue>.Of)), IRefreshable
    {
        public DataSource? Source => source;

        // Source des lignes (relations N-N : suivi des associations en mémoire, ou serveur en direct)
        public ITableStore? Store => store;

        // Refresh : lignes relues dans la source, requête de toutes ses lignes (All) à relire
        public void Refresh()
        {
            if (store == null) return;
            runtime.Logged(atom);
            var record = Type.ToRecord();
            _sourceMutableIndex.Clear();
            foreach (var row in store.Read(runtime._app.Data.RowLimit)) _sourceMutableIndex.Add(DValue<RecordValue>.Of(runtime.Row(source!, row, record)));
            _all = null;
        }

        public SourceTable Detach(string variable) => new(runtime, variable, source, Type.ToRecord(), Current, null);

        // Toutes les lignes de la source en requête déléguée, hors du cache : celles d'une galerie dont Items est la table
        QueryTable? _all;
        public QueryTable? All => store == null ? null : _all ??= new QueryTable(runtime, this, new TableQuery(null, [], null));

        // Requête déléguée (Runtime.Delegation) : première page lue (un refus de la source fait l'erreur de la formule), les
        // suivantes à la demande
        public async Task<FormulaValue> QueryAsync(TableQuery query)
        {
            var table = new QueryTable(runtime, this, query);
            return await table.LoadAsync(1) ?? (FormulaValue)table;
        }

        // Page d'une requête déléguée : lignes lues dans la source, hors du cache
        public async Task<(IReadOnlyList<RecordValue> Rows, string? Next, ErrorValue? Error)> PageAsync(TableQuery query, int size, string? next)
        {
            var page = new Page([], null);
            if (await Write(async () => page = await store!.QueryAsync(query, size, next)) is { } error) return ([], null, error);
            var record = Type.ToRecord();
            return ([.. page.Rows.Select(row => runtime.Row(source!, row, record))], page.Next, null);
        }

        // Aucune valeur : comme le moteur, vide, ou division par zéro pour une moyenne
        public async Task<FormulaValue> AggregateAsync(TableQuery query, Aggregate aggregate, string? column, FormulaType type)
        {
            double value = 0;
            if (await Write(async () => value = await store!.AggregateAsync(query, aggregate, column)) is { } error) return error;
            return type == FormulaType.Decimal ? FormulaValue.New((decimal)value) : FormulaValue.New(value);
        }

        IEnumerable<RecordValue> Current => _sourceMutableIndex.Where(r => r.IsValue).Select(r => r.Value);

        string? Key => source?.PrimaryKey is { } k && Type.ToRecord().FieldNames.Contains(k) ? k : null;

        object KeyOf(RecordValue row) => Runtime.KeyOf(row, Key)!;

        int IndexOf(RecordValue record)
        {
            var rows = _sourceMutableIndex;
            if (Runtime.KeyOf(record, Key) is { } id)
                return Enumerable.Range(0, rows.Count).FirstOrDefault(i => rows[i].IsValue && Equals(Runtime.KeyOf(rows[i].Value, Key), id), -1);
            var simple = record.Fields.Where(f => f.Value is StringValue or NumberValue or BooleanValue or DateValue or DateTimeValue or GuidValue or OptionSetValue).ToList();
            return Enumerable.Range(0, rows.Count).FirstOrDefault(i => rows[i].IsValue
                && simple.All(f => rows[i].Value.Type.FieldNames.Contains(f.Name) && Equals(rows[i].Value.GetField(f.Name).ToObject(), f.Value.ToObject())), -1);
        }

        public override Task<RecordValue> FindAsync(RecordValue baseRecord, CancellationToken cancel, bool mutationCopy)
        {
            var index = IndexOf(baseRecord);
            if (index < 0) return Task.FromResult<RecordValue>(null!);
            var row = _sourceMutableIndex[index].Value;
            if (mutationCopy && row.TryShallowCopy(out var copy))
            {
                _sourceMutableIndex[index] = DValue<RecordValue>.Of((RecordValue)copy);
                row = (RecordValue)copy;
            }
            return Task.FromResult(row);
        }

        public override async Task<DValue<BooleanValue>> RemoveAsync(IEnumerable<FormulaValue> recordsToRemove, bool all, CancellationToken cancel)
        {
            runtime.Logged(atom);
            foreach (var record in recordsToRemove.OfType<RecordValue>())
            {
                // Ligne supprimée par sa clé, en cache ou non (requête déléguée) ; absente de la source (déjà supprimée, y
                // compris par un autre) : erreur, et retirée du cache
                var index = IndexOf(record);
                var id = Runtime.KeyOf(index >= 0 ? _sourceMutableIndex[index].Value : record, Key);
                if (store != null && id != null)
                {
                    var deleted = false;
                    if (await Write(async () => deleted = await store.DeleteAsync(id)) is { } failed) return DValue<BooleanValue>.Of(failed);
                    if (index >= 0) _sourceMutableIndex.RemoveAt(index);
                    if (!deleted) return Missing(RemoveNotFound(source, id));
                    continue;
                }
                if (index < 0) return Missing(RemoveNotFound());
                _sourceMutableIndex.RemoveAt(index);
            }
            return DValue<BooleanValue>.Of(FormulaValue.New(true));
        }

        static DValue<BooleanValue> Missing(string message) => DValue<BooleanValue>.Of(FormulaValue.NewError(
            new ExpressionError { Kind = ErrorKind.NotFound, Message = message }));

        // Clear et ClearCollect : collections seulement (doc Microsoft : Clear)
        public override Task<DValue<BooleanValue>> ClearAsync(CancellationToken cancel) =>
            Task.FromResult(DValue<BooleanValue>.Of(FormulaValue.NewError(new ExpressionError
                { Kind = ErrorKind.InvalidArgument, Message = T($"Clear : collections seulement, RemoveIf(table, true) pour une table") })));

        public override bool TryShallowCopy(out FormulaValue copy)
        {
            copy = new SourceTable(runtime, atom, source, Type.ToRecord(), Current, store);
            return true;
        }

        public override async Task<DValue<RecordValue>> PatchCoreAsync(RecordValue baseRecord, RecordValue changeRecord, CancellationToken cancel)
        {
            runtime.Logged(atom);
            if (runtime.Reject(source, changeRecord, baseRecord) is { } rejected) return DValue<RecordValue>.Of(rejected);
            if (Key is not { } k) return await base.PatchCoreAsync(baseRecord, changeRecord, cancel);
            // La clé d'une ligne ne change pas (Update d'un record sans clé : clé vide)
            var changes = changeRecord.Type.FieldNames.Contains(k)
                ? FormulaValue.NewRecordFromFields(changeRecord.Fields.Where(f => f.Name != k))
                : changeRecord;
            // Pièces jointes : écrites à part, après la ligne ; la ligne garde sa lecture de la source
            var whole = changeRecord;
            (changes, var attachments) = SplitAttachments(source, changes);
            changeRecord = changes;
            async Task<ErrorValue?> Attach(object key) => attachments == null || store == null ? null
                : await Write(() => runtime.WriteAttachmentsAsync(source!, store, key, attachments), baseRecord);
            // Ligne introuvable (supprimée, clé inventée) ou enregistrement de base sans clé (Patch(T, Defaults(T), …)) : la
            // ligne est recréée, comme le fait Dataverse (upsert, vérifié dans Power Apps), avec les seuls changements et la
            // clé de la base : les autres champs de la base ne sont pas repris (relevé). La clé vide d'abord : sans elle,
            // IndexOf retrouverait une ligne existante par ses champs simples
            var index = baseRecord.Type.FieldNames.Contains(k) && baseRecord.GetField(k) is BlankValue ? -1 : IndexOf(baseRecord);
            if (index < 0)
            {
                // Base sans clé (Patch(T, Defaults(T), …)) : la création prend les valeurs par défaut de la base, tout
                // comme avant. Base avec clé introuvable (ligne supprimée entre-temps) : recréée avec les seuls
                // changements et la clé, les champs de la base ne sont pas repris (relevé)
                var key = Runtime.KeyOf(baseRecord, k);
                if (store == null || key == null) return await AppendAsync(Merged(baseRecord, whole, key != null ? k : null), cancel);
                var row = Merged(baseRecord, changeRecord, k);
                // Ligne hors du cache (requête déléguée) : modifiée par sa clé, le cache reste tel quel
                IReadOnlyList<IReadOnlyDictionary<string, object>> found = [];
                if (await Write(async () => found = (await store.QueryAsync(new TableQuery(new Comparison(k, Op.Eq, key), [], 1), 1)).Rows, baseRecord) is { } failed)
                    return DValue<RecordValue>.Of(failed);
                if (found.Count > 0)
                {
                    if ((await Write(() => store.UpdateAsync(key, runtime.Raw(source!, changes)), baseRecord) ?? await Attach(key)) is { } updateFailed)
                        return DValue<RecordValue>.Of(updateFailed);
                    return DValue<RecordValue>.Of(Merged(runtime.Row(source!, found[0], Type.ToRecord()), changes));
                }
                // Absente de la source : créée avec sa clé et les seuls changements (les colonnes en lecture seule et vides
                // sont exclues), comme l'ajoute le cache (connecteur tabulaire : pas d'upsert, la source refuse)
                var created = runtime.Raw(source!, row).Where(v => v.Key != k && v.Value != null
                    && source!.Columns!.First(c => c.Name == v.Key) is { ReadOnly: false }).ToDictionary(StringComparer.Ordinal);
                if ((await Write(() => store.UpdateAsync(key, created), baseRecord) ?? await Attach(key)) is { } refused)
                    return DValue<RecordValue>.Of(refused);
                return await base.AppendAsync(row, cancel);
            }
            if (store == null) return await base.PatchCoreAsync(baseRecord, changes, cancel);
            // Seules les colonnes qui diffèrent de la ligne connue sont écrites, comme le player (relevé)
            var raw = runtime.Raw(source!, changes);
            var current = runtime.Raw(source!.Columns!.Where(c => raw.ContainsKey(c.Name)), _sourceMutableIndex[index].Value);
            var changed = raw.Where(c => !current.TryGetValue(c.Key, out var v) || !Equals(v, c.Value))
                .ToDictionary(StringComparer.Ordinal);
            var rowKey = KeyOf(_sourceMutableIndex[index].Value);
            if ((await Write(() => store.UpdateAsync(rowKey, changed), baseRecord) ?? await Attach(rowKey)) is { } error)
                return DValue<RecordValue>.Of(error);
            return await base.PatchCoreAsync(baseRecord, changes, cancel);
        }

        // Fusion : les changements d'abord. `keyFromBase` posé (recréation d'une ligne avec clé, relevé) : la base ne prête
        // que sa clé, le reste est vide ; sinon (base sans clé avec ses valeurs par défaut, ligne relue de la source) la
        // base prête ses champs, vides à défaut
        RecordValue Merged(RecordValue baseRecord, RecordValue changeRecord, string? keyFromBase = null)
        {
            var record = Type.ToRecord();
            FormulaValue Field(string n) => changeRecord.Type.FieldNames.Contains(n) ? changeRecord.GetField(n)
                : (keyFromBase == null || n == keyFromBase) && baseRecord.Type.FieldNames.Contains(n)
                ? baseRecord.GetField(n) : FormulaValue.NewBlank(record.GetFieldType(n));
            return FormulaValue.NewRecordFromFields(record, record.FieldNames.Select(n => new NamedValue(n, Field(n))));
        }

        // Relate / Unrelate : ligne retrouvée comme pour Patch (null : introuvable), puis un de ses champs remplacé
        public RecordValue? Find(RecordValue record) => IndexOf(record) is var i and >= 0 ? _sourceMutableIndex[i].Value : null;

        public async Task<ErrorValue?> ReplaceFieldAsync(RecordValue row, string field, FormulaValue value)
        {
            runtime.Logged(atom);
            if (store != null && await Write(() => store.UpdateAsync(KeyOf(row),
                    runtime.Raw(source!, FormulaValue.NewRecordFromFields(new NamedValue(field, value))))) is { } error)
                return error;
            var rows = _sourceMutableIndex;
            var index = Enumerable.Range(0, rows.Count).First(i => rows[i].IsValue && ReferenceEquals(rows[i].Value, row));
            _sourceMutableIndex[index] = DValue<RecordValue>.Of(FormulaValue.NewRecordFromFields(row.Type,
                row.Fields.Select(f => f.Name == field ? new NamedValue(field, value) : f)));
            return null;
        }

        // Écriture refusée par la source : erreur signalée par la source (ErrorKind.Sync, doc Microsoft : Errors), ligne écrite pour Errors
        async Task<ErrorValue?> Write(Func<Task> write, RecordValue? row = null)
        {
            try
            {
                await write();
                return null;
            }
            catch (RejectedException e)
            {
                return runtime.Rejected(ErrorKind.Sync, e.Message, null, row);
            }
        }

        // Ajout (Collect, SubmitForm en création) : ligne telle que la source l'a enregistrée, clé comprise
        public override async Task<DValue<RecordValue>> AppendAsync(RecordValue record, CancellationToken cancel)
        {
            runtime.Written(atom);
            // Ligne d'une erreur d'ajout : vide (vérifié dans Power Apps)
            var empty = FormulaValue.NewRecordFromFields(record.Type, record.Type.FieldNames.Select(n => new NamedValue(n, EmptyOf(record.Type.GetFieldType(n)))));
            if (runtime.Reject(source, record, empty) is { } rejected) return DValue<RecordValue>.Of(rejected);
            if (source?.Tabular != null && runtime.RejectIncomplete(source, record, empty) is { } incomplete) return DValue<RecordValue>.Of(incomplete);
            if (store != null)
            {
                IReadOnlyDictionary<string, object>? row = null;
                if (await Write(async () => row = await store.InsertAsync(runtime.Raw(source!, record)), empty) is { } error) return DValue<RecordValue>.Of(error);
                // Pièces jointes : écrites sur la ligne créée
                if (SplitAttachments(source, record).Attachments is { } attachments && source!.PrimaryKey is { } pk
                    && await Write(() => runtime.WriteAttachmentsAsync(source, store, row![pk], attachments), empty) is { } attachError)
                    return DValue<RecordValue>.Of(attachError);
                record = runtime.Row(source!, row!, Type.ToRecord());
            }
            else if (Key is { } k && Runtime.KeyOf(record, k) == null)
                record = FormulaValue.NewRecordFromFields(record.Fields.Where(f => f.Name != k).Append(new NamedValue(k,
                    Type.ToRecord().GetFieldType(k) == FormulaType.Guid ? FormulaValue.New(Guid.NewGuid())
                    : FormulaValue.New(Current.Select(r => Runtime.KeyOf(r, k)).OfType<double>().DefaultIfEmpty().Max() + 1))));
            return await base.AppendAsync(record, cancel);
        }
    }

    // Relate(relation, ligne) : le lookup de la ligne dans la table liée vise la ligne de la relation ;
    // Unrelate : il est vidé, mais seulement s'il vise aujourd'hui la ligne de la relation. Ligne retrouvée
    // comme pour Patch ; introuvable ou hors de la relation : erreur NotFound, rien n'est changé.
    async Task<FormulaValue> RelateAsync(string name, RelatedTable relation, RecordValue record, bool relate, FormulaType returnType)
    {
        if (relation.Lookup is not { } lookup
            || !_types.Globals.TryLookupSlot(relation.Target.Name, out var slot) || _globalValues.Get(slot) is not SourceTable keyed)
            return Error(T($"{name} : relation non prise en charge"), returnType);
        if (keyed.Find(record) is not { } row)
            return NotFound(T($"{name} : ligne introuvable"), returnType);
        if (!relate && !(row.GetField(lookup) is RecordValue linked && HasKey(linked, relation.Source.PrimaryKey, relation.Id)))
            return NotFound(T($"{name} : la ligne n'est pas dans cette relation"), returnType);
        var field = keyed.Type.ToRecord().GetFieldType(lookup);
        var replaced = await keyed.ReplaceFieldAsync(row, lookup, relate && field is RecordType linkedType
            ? new LinkedRecord(this, relation.Source, relation.Id, linkedType)
            : FormulaValue.NewBlank(field));
        return (FormulaValue?)replaced ?? FormulaValue.New(true);
    }

    // Colonne N-N lue dans la portée de ligne d'une fonction de table (Filter, CountIf, AddColumns, ForAll, avec ou sans As) :
    // refusée à la compilation comme dans Studio, sur la source comme sur une collection copiée (relevé). Sur un enregistrement
    // (First(…).Contacts, ThisItem.Contacts), elle reste lisible.
    const string ManyInRowScope = "La colonne spécifiée n'est pas accessible dans ce contexte.";

    bool ReadsManyInRowScope(CheckResult check)
    {
        var names = _app.Data.Sources.SelectMany(s => s.Columns ?? []).Where(c => c.Type == ColumnType.ManyToMany)
            .SelectMany(c => new[] { c.Name, c.Display }).OfType<string>().ToHashSet(StringComparer.Ordinal);
        if (names.Count == 0 || check.Binding is not { } binding) return false;
        var scan = new ManyScan(binding, names);
        check.Parse.Root.Accept(scan);
        return scan.Found;
    }

    // Champ de ligne implicite (Contacts) ou par l'enregistrement de la portée (ThisRecord.Contacts, e.Contacts), de type table
    sealed class ManyScan(TexlBinding binding, HashSet<string> names) : IdentityTexlVisitor
    {
        public bool Found;

        public override void Visit(FirstNameNode node) =>
            Found |= binding.GetInfo(node) is { Kind: BindKind.LambdaField } && Many(node, node.Ident.Name.Value);

        public override bool PreVisit(DottedNameNode node)
        {
            Found |= node.Left is FirstNameNode left && binding.GetInfo(left) is { Kind: BindKind.LambdaFullRecord }
                && Many(node, node.Right.Name.Value);
            return true;
        }

        bool Many(TexlNode node, string name) => names.Contains(name) && binding.GetType(node).IsTable;
    }

    // Relate(relation N-N, ligne) / Unrelate : la table d'intersection associe (ou dissocie) la ligne de la relation et la ligne visée.
    // Ligne visée retrouvée dans le cache de la table liée comme pour Patch (introuvable : NotFound, rien de changé). L'association
    // elle-même passe par la source (store) : déjà présente (Relate) ou absente (Unrelate), sans effet ni erreur, comme au player
    // (relevé). Les règles d'erreur sur la ligne introuvable sont celles du 1-N.
    async Task<FormulaValue> RelateManyAsync(string name, RelatedManyTable relation, RecordValue record, bool relate, FormulaType returnType)
    {
        if (StoreOf(relation.Source) is not { } store || relation.Source.Columns!.FirstOrDefault(c => c.Name == relation.Navigation)?.NtoN is null)
            return Error(T($"{name} : relation non prise en charge"), returnType);
        if (_types.Globals.TryLookupSlot(relation.Target.Name, out var slot) is false || _globalValues.Get(slot) is not SourceTable keyed
            || keyed.Find(record) is not { } row || Runtime.KeyOf(row, relation.Target.PrimaryKey) is not Guid other)
            return NotFound(T($"{name} : ligne introuvable"), returnType);
        try
        {
            if (relate) await store.RelateAsync(relation.Navigation, relation.Id, other);
            else await store.UnrelateAsync(relation.Navigation, relation.Id, other);
        }
        catch (RejectedException e)
        {
            return Rejected(ErrorKind.Sync, e.Message, null, row);
        }
        Written("v:" + relation.Source.Name);
        Invalidate("v:" + relation.Target.Name);
        return FormulaValue.New(true);
    }

    static FormulaValue NotFound(string message, FormulaType type) =>
        FormulaValue.NewError(new ExpressionError { Kind = ErrorKind.NotFound, Message = message }, type);

    // Message du Remove d'une ligne introuvable, relevé au player : la réponse du serveur Dataverse, à la ligne, reste en anglais
    // (nom logique de l'entité, le nom de schéma n'étant pas dans le .msapr) ; première phrase seule sans table Dataverse ni clé
    static string RemoveNotFound(DataSource? source = null, object? key = null) =>
        NetworkError("Remove", RecordNotFound())
        + (source is { Tabular: null, LogicalName: { } entity } && key is Guid id
            ? "\n" + T($"Réponse du serveur : [{source.Name}] Entity '{entity}' With Id = {id} Does Not Exist")
            : "");

    static string RecordNotFound() => T($"L’enregistrement spécifié est introuvable.");
}
