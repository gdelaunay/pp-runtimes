// Fonctions canvas hors navigation, saisie et formulaires : Remove, RemoveIf, UpdateIf, Update, GroupBy, Ungroup
// (Runtime.Tables), User() et Param() (RunContext), Launch (noté dans le rapport et joué par l'UI), SaveData / LoadData / ClearData (stockage en
// mémoire, propre au cas ; avec une UI, gardé par le navigateur : effets save / clear, Restore au démarrage), Errors et Revert (erreurs du dernier SubmitForm, Patch ou Collect en échec par table), Choices
// (valeurs d'un choix), DataSourceInfo (métadonnées du .msapr), RecordInfo, HashTags, Validate, Defaults et Relate / Unrelate
// (Runtime.Data).
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Types;
using PpCanvas.Typing;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    readonly Dictionary<string, List<RecordValue>> _saved = new(StringComparer.Ordinal);
    // Données de SaveData gardées par l'hôte d'une session précédente (le navigateur), typées à la lecture d'après la collection
    readonly Dictionary<string, Func<RecordType, List<RecordValue>>> _restored = new(StringComparer.Ordinal);

    // Données de SaveData rendues par l'hôte avant le démarrage : nom → lecteur des lignes au type de la collection
    public void Restore(IReadOnlyDictionary<string, Func<RecordType, List<RecordValue>>> saved)
    {
        foreach (var (key, rows) in saved) _restored[key] = rows;
    }

    List<RecordValue>? Saved(string key, RecordType type)
    {
        if (_saved.TryGetValue(key, out var saved)) return saved;
        if (!_restored.Remove(key, out var restore)) return null;
        return _saved[key] = restore(type);
    }
    // PDF(contrôle) : référence de blob d'un contrôle rendu en PDF, une par contrôle et stable (relevé : appres://blobmanager/
    // <32 hex>/<n>, comme Image du stylet et les pièces jointes)
    readonly Dictionary<string, string> _pdfRefs = new(StringComparer.Ordinal);
    readonly string _pdfStore = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    // Erreurs du dernier enregistrement en échec, par table
    readonly Dictionary<string, List<(string Message, string Kind, RecordValue? Record, string? Column)>> _sourceErrors = new(StringComparer.Ordinal);

    // Launch(adresse, nom1, valeur1…) ou Launch(adresse, {nom: valeur…}, cible?) : paramètres ajoutés à la requête de l'adresse,
    // encodés ; LaunchTarget.Replace : la page même, sinon un nouvel onglet (doc Microsoft : Launch)
    (string Url, bool Replace) LaunchUrl(IReadOnlyList<FormulaValue> args)
    {
        var parameters = args is [_, RecordValue record, ..]
            ? record.Fields.Select(f => (f.Name, Text(f.Value)))
            : args.Skip(1).Chunk(2).Where(p => p.Length == 2).Select(p => (Text(p[0]), Text(p[1])));
        var query = string.Join("&", parameters.Select(p => $"{Uri.EscapeDataString(p.Item1)}={Uri.EscapeDataString(p.Item2)}"));
        var address = Text(args[0]);
        var url = query.Length == 0 ? address : address + (address.Contains('?') ? "&" : "?") + query;
        return (url, args is [_, RecordValue, OptionSetValue { Option: "Replace" }, ..]);
    }

    // Null : fonction non prise en charge
    async Task<FormulaValue?> InvokeMoreAsync(string name, IReadOnlyList<FormulaValue> args, FormulaType returnType)
    {
        var ok = FormulaValue.New(true);
        switch (name)
        {
            case "__Track" when args is [StringValue tracked, StringValue function, var result]:
                if (result is ErrorValue rejected)
                    foreach (var e in rejected.Errors)
                        _notices.AddOrUpdate(e, NetworkError(function.Value, $"[{tracked.Value}] {e.Message}"));
                if (result is ErrorValue error)
                    SetSourceErrors(tracked.Value, [.. error.Errors.Select(e => _rejections.TryGetValue(e, out var r)
                        ? (e.Message, e.Kind.ToString(), r.Record, r.Column)
                        : (e.Message, e.Kind.ToString(), (RecordValue?)null, (string?)null))]);
                else ClearSourceErrors(tracked.Value, result as RecordValue);
                return result;
            case "Remove" when args is [TableValue table, ..]:
                return await RemoveAsync(table, args.Skip(1));
            case "RemoveIf" when args is [TableValue table, ..]:
                return await RemoveIfAsync(table, args.Skip(1));
            case "UpdateIf" when args is [TableValue table, ..] && args.Count % 2 == 1:
                return await UpdateIfAsync(table, [.. args.Skip(1)], returnType);
            case "Update" when args is [TableValue table, RecordValue old, RecordValue replacement, ..]:
                return await UpdateAsync(table, old, replacement, args.Count > 3 && args[3] is OptionSetValue { Option: "All" });
            case "GroupBy" when args is [TableValue table, .., StringValue group] && returnType is TableType grouped:
                return GroupBy(table, group.Value, grouped);
            case "Ungroup" when args is [TableValue table, StringValue group] && returnType is TableType ungrouped:
                return Ungroup(table, group.Value, ungrouped);
            case "HashTags" when args is [var text]:
                return CanvasLibrary.Texts(HashTag().Matches(Text(text)).Select(m => m.Value));
            case "RecordInfo" when args is [var record, _]:
                return RecordInfo(record, returnType);
            case "User":
                return User();
            // PDF(contrôle, nom?) : le player rend le contrôle en PDF et renvoie la référence du fichier ; sans contenu produit
            // ici, la référence seule, la même pour un même contrôle (relevé)
            case "PDF" when args is [var printed, ..]:
                var printedName = printed is ControlRecord recordArg ? recordArg.Element.Name : Canonical(printed);
                if (!_pdfRefs.TryGetValue(printedName, out var reference))
                {
                    reference = $"appres://blobmanager/{_pdfStore}/{_pdfRefs.Count + 1}";
                    _pdfRefs[printedName] = reference;
                }
                return FormulaValue.New(reference);
            case "Param" when args is [var p]:
                return _context.Params.TryGetValue(Text(p), out var value) ? FormulaValue.New(value) : FormulaValue.NewBlank(returnType);
            case "Launch" when args.Count > 0:
                var (url, replace) = LaunchUrl(args);
                Launches.Add(url);
                _effects.Add(new Effect("launch", url, replace));
                return ok;
            case "SaveData" when args is [TableValue table, var key]:
                _saved[Text(key)] = Rows(table);
                _restored.Remove(Text(key));
                _effects.Add(new Effect("save", Text(key), Data: table));
                return ok;
            case "LoadData" when args is [TableValue table, var key, ..]:
                if (Saved(Text(key), table.Type.ToRecord()) is not { } saved)
                    return args.Count > 2 && args[2] is BooleanValue { Value: true } ? ok : Error(T($"LoadData : aucune donnée enregistrée sous « {Text(key)} »"), returnType);
                // Lignes ajoutées à la collection (doc Microsoft)
                foreach (var row in saved)
                    if (await table.AppendAsync(Coerce(row, table.Type.ToRecord()) as RecordValue ?? row, CancellationToken.None) is { IsError: true } failed)
                        return failed.Error;
                return ok;
            case "ClearData":
                if (args.Count == 0)
                {
                    _saved.Clear();
                    _restored.Clear();
                }
                else
                {
                    _saved.Remove(Text(args[0]));
                    _restored.Remove(Text(args[0]));
                }
                _effects.Add(new Effect("clear", args.Count == 0 ? null : Text(args[0])));
                return ok;
            case "Errors" when args.Count > 0 && returnType is TableType errors:
                var errorRecord = errors.ToRecord();
                return FormulaValue.NewTable(errorRecord, SourceErrors(args[0], args.Count > 1 ? args[1] as RecordValue : null)
                    .Select(e => Conform(FormulaValue.NewRecordFromFields(
                        new NamedValue("Record", e.Record as FormulaValue ?? FormulaValue.NewBlank(errorRecord.GetFieldType("Record"))),
                        new NamedValue("Column", e.Column == null ? FormulaValue.NewBlank(FormulaType.String) : FormulaValue.New(e.Column)),
                        new NamedValue("Message", FormulaValue.New(e.Message)),
                        new NamedValue("Error", OptionValue(e.Kind, errorRecord.GetFieldType("Error")))), errorRecord)));
            case "Defaults" when args is [var table] && returnType is RecordType defaults:
                return Defaults(table, defaults);
            // Sans serveur, Revert vide seulement les erreurs de la table
            case "Revert" when args.Count > 0:
                if (SourceName(args[0]) is { } source && _sourceErrors.Remove(source)) Invalidate("e:" + source);
                return ok;
            // Colonne de choix d'une liste SharePoint : ses valeurs lues par le connecteur, {Value} par choix (relevé)
            case "__Choices" when args is [_, StringValue table, StringValue field] && returnType is TableType values
                && Source(table.Value) is { } list && list.Columns?.FirstOrDefault(c => c.Names.Contains(field.Value)) is { Values: { } entity }
                && StoreOf(list) is PpCanvas.Data.TabularStore store:
                return FormulaValue.NewTable(values.ToRecord(), (await store.ValuesAsync(entity))
                    .Select(v => FormulaValue.NewRecordFromFields(values.ToRecord(), new NamedValue("Value", FormulaValue.New(v)))));
            case "__Choices" when args is [var column, _, _]:
                // Hors connecteur (données en mémoire) : aucun choix connu
                return await InvokeMoreAsync("Choices", [column], returnType) ?? (returnType is TableType empty ? FormulaValue.NewTable(empty.ToRecord()) : null);
            case "Choices" when returnType is TableType choices && choices.ToRecord().GetFieldType("Value") is OptionSetValueType os:
                return FormulaValue.NewTable(choices.ToRecord(), os.LogicalNames
                    .Select(n => os.TryGetValue(n.Value, out var option) ? option : null).OfType<OptionSetValue>()
                    .Select(o => FormulaValue.NewRecordFromFields(choices.ToRecord(), new NamedValue("Value", o))));
            // Premier argument : colonne de relation 1-N d'une ligne (RelatedTable), ou N-N (RelatedManyTable), comme ThisItem.'Tâches pp'
            case "Relate" or "Unrelate" when args is [RelatedTable relation, RecordValue record]:
                return await RelateAsync(name, relation, record, name == "Relate", returnType);
            case "Relate" or "Unrelate" when args is [RelatedManyTable relation, RecordValue record]:
                return await RelateManyAsync(name, relation, record, name == "Relate", returnType);
            case "Relate" or "Unrelate":
                return Error(T($"{name} : attendu une relation d'une ligne (ligne.'Relation')"), returnType);
            // Colonne passée en texte (nom logique), sinon ligne d'origine (record ou vide)
            case "Validate" when args is [var table, StringValue column, var checkedValue]:
                return Validate(table, column.Value, checkedValue);
            // Changements vérifiés dans leur ordre d'écriture, gardé par le record (littéral, variable ou formule : relevé)
            case "Validate" when args is [var table, var row and (RecordValue or BlankValue), RecordValue changes]:
            {
                var order = new List<string>();
                await foreach (var field in changes.GetOriginalFieldsAsync(CancellationToken.None)) order.Add(field.Name);
                return Validate(table, row, changes, order);
            }
            case "DataSourceInfo" when args is [var table, OptionSetValue info, ..]:
                return DataSourceInfo(SourceName(table), info.Option, args.Count > 2 ? Text(args[2]) : null, returnType);
        }
        return null;
    }

    // Hashtag : # suivi de lettres, chiffres, _ ou symboles monétaires, dont au moins une lettre ou un chiffre (doc Microsoft :
    // HashTags, « #$*(#@ » n'en contient aucun)
    [GeneratedRegex(@"#(?=[_\p{Sc}]*[\p{L}\p{N}])[\p{L}\p{N}_\p{Sc}]+")]
    private static partial Regex HashTag();

    // RecordInfo(ligne, info) : sans permissions locales, tout est permis sur une ligne Dataverse (ligne qui a la clé primaire
    // d'une table du .msapr, aussi copiée dans une collection) ; faux pour un record vide, erreur hors Dataverse (doc Microsoft)
    FormulaValue RecordInfo(FormulaValue record, FormulaType type) => record switch
    {
        BlankValue => FormulaValue.New(false),
        RecordValue r when _app.Data.Sources.Any(s => s.Columns != null && s.PrimaryKey is { } key && r.Type.FieldNames.Contains(key)) => FormulaValue.New(true),
        _ => Error(T($"RecordInfo : ligne d'une table Dataverse attendue"), type),
    };

    RecordValue User()
    {
        string Field(string name, string fallback) => _context.User.TryGetValue(name, out var v) ? v : fallback;
        return FormulaValue.NewRecordFromFields(CanvasLibrary.UserRecord,
            new NamedValue("FullName", FormulaValue.New(Field("FullName", "Utilisateur de test"))),
            new NamedValue("Email", FormulaValue.New(Field("Email", "test@example.com"))),
            new NamedValue("Image", FormulaValue.New(Field("Image", ""))),
            new NamedValue("EntraObjectId", FormulaValue.New(Guid.TryParse(Field("EntraObjectId", ""), out var id) ? id : Guid.Empty)));
    }

    // Nom de la source (table Dataverse ou collection) dont la valeur est passée en argument
    string? SourceName(FormulaValue table)
    {
        foreach (var symbol in _types.Globals.SymbolNames)
            if (_types.Globals.TryLookupSlot(symbol.Name.Value, out var slot) && ReferenceEquals(_globalValues.Get(slot), table)) return symbol.Name.Value;
        return null;
    }

    IEnumerable<(string Message, string Kind, RecordValue? Record, string? Column)> SourceErrors(FormulaValue table, RecordValue? record)
    {
        if (SourceName(table) is not { } source) return [];
        Track("e:" + source);
        return _sourceErrors.TryGetValue(source, out var list) ? list.Where(e => record == null || e.Record != null && Same(record, e.Record)) : [];
    }

    // Valeur d'un enum du catalogue (ErrorKind d'une erreur, Layout d'un écran…) à partir de son nom
    static FormulaValue OptionValue(string option, FormulaType type) =>
        type is OptionSetValueType os && os.TryGetValue(option, out var value) ? value : FormulaValue.NewBlank(type);

    // Erreurs gardées par ligne, comme Studio (vérifié dans Power Apps) : un enregistrement en échec remplace celles de ses lignes
    // et ajoute les siennes à la fin (une par colonne ou ligne rejetée) ; réussi, il efface celles de sa ligne (toutes pour une
    // écriture de plusieurs lignes). Collections : aucune erreur de source (Errors reste vide, vérifié dans Power Apps)
    void SetSourceErrors(string? source, List<(string Message, string Kind, RecordValue? Record, string? Column)> errors)
    {
        if (source == null || !_types.Tables.ContainsKey(source)) return;
        var kept = _sourceErrors.GetValueOrDefault(source)?.Where(old => !errors.Any(e => SameRow(source, old.Record, e.Record))) ?? [];
        _sourceErrors[source] = [.. kept, .. errors];
        Invalidate("e:" + source);
    }

    void ClearSourceErrors(string? source, RecordValue? written)
    {
        if (source == null || !_sourceErrors.TryGetValue(source, out var list)) return;
        if (written == null) _sourceErrors.Remove(source);
        else list.RemoveAll(e => SameRow(source, e.Record, written));
        Invalidate("e:" + source);
    }

    // Même ligne : même clé primaire, sinon mêmes valeurs (ligne sans clé : ajout)
    bool SameRow(string source, RecordValue? a, RecordValue? b) =>
        a != null && b != null && (Source(source)?.PrimaryKey is { } key && KeyOf(a, key) is { } ka
            ? Equals(ka, KeyOf(b, key))
            : Same(a, b));

    FormulaValue DataSourceInfo(string? source, string info, string? columnName, FormulaType type)
    {
        var column = Source(source)?.Columns!.FirstOrDefault(c => c.Names.Contains(columnName));
        // Collections et sources sans métadonnées : tout est permis
        if (info.EndsWith("Permission")) return FormulaValue.New(true);
        if (column == null) return FormulaValue.NewBlank(type);
        return info switch
        {
            "DisplayName" => FormulaValue.New(column.Display ?? column.Name),
            "Required" => FormulaValue.New(column.Required),
            "MaxLength" when column.MaxLength is { } n => FormulaValue.New(n),
            "MaxValue" when column.MaxValue is { } n => FormulaValue.New(n),
            "MinValue" when column.MinValue is { } n => FormulaValue.New(n),
            _ => FormulaValue.NewBlank(type),
        };
    }
}
