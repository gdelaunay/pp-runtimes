// Pièces jointes d'une ligne (colonne {Attachments} : Dataverse, notes avec document ; liste SharePoint, par le connecteur), relevé au player :
// - lecture : {AbsoluteUri, DisplayName, Id, Value}, Value en appres://datasources/<table>/table/<nom logique>/rows/<clé>/attachment/
//   <AbsoluteUri encodé> ; lues une fois par ligne, relues après une écriture du runtime (le player garde sa lecture jusqu'au
//   rechargement) ;
// - écriture (Patch, SubmitForm) : la table voulue est comparée aux pièces de la ligne par Value ; une pièce absente est retirée,
//   un fichier déposé (appres://blobmanager/…) est joint sous son nom (Name, DisplayName, sinon celui du dépôt).
using System.Collections.Concurrent;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Pièces lues, par table et clé de ligne
    readonly ConcurrentDictionary<(string Source, object Key), IReadOnlyList<SourceAttachment>> _attachments = new();

    IReadOnlyList<SourceAttachment> AttachmentsOf(DataSource source, object key) =>
        StoreOf(source) is { } store ? _attachments.GetOrAdd((source.Name, key), _ => store.Attachments(key)) : [];

    // Value d'une pièce, au format du player : `/` et `?` de l'adresse encodés, `%` doublé
    // (liste SharePoint : …/table/<id de la liste>/rows/<clé>/reference/<adresse du contenu par le connecteur>, relevé)
    static string AttachmentValue(DataSource source, object key, SourceAttachment a) =>
        $"appres://datasources/{Uri.EscapeDataString(source.Name)}/table/{source.Tabular?.Table ?? source.LogicalName}/rows/{key}/"
        + (a.Reference != null ? "reference/" : "attachment/")
        + (a.Reference ?? a.AbsoluteUri).Replace("%", "%25").Replace("/", "%2F").Replace("?", "%3F");

    // Colonne {Attachments} d'une ligne, lue à l'énumération
    sealed class AttachmentTable(Runtime runtime, DataSource source, object key, RecordType type) : TableValue(type)
    {
        public override IEnumerable<DValue<RecordValue>> Rows => runtime.AttachmentsOf(source, key)
            .Select(a => DValue<RecordValue>.Of(FormulaValue.NewRecordFromFields(Type.ToRecord(),
                Type.ToRecord().FieldNames.Select(n => new NamedValue(n, FormulaValue.New(n switch
                {
                    "AbsoluteUri" => a.AbsoluteUri,
                    "DisplayName" => a.Name,
                    "Id" => a.Id,
                    _ => AttachmentValue(source, key, a),
                }))))))
            .ToList();
    }

    // Changements sans leurs pièces jointes, et la table de pièces voulue (null : non changée)
    static (RecordValue Changes, TableValue? Attachments) SplitAttachments(DataSource? source, RecordValue changes)
    {
        if (source?.Columns?.FirstOrDefault(c => c.Type == ColumnType.Attachments) is not { } column
            || !changes.Type.FieldNames.Contains(column.Name))
            return (changes, null);
        return (FormulaValue.NewRecordFromFields(changes.Fields.Where(f => f.Name != column.Name)), changes.GetField(column.Name) as TableValue);
    }

    // Écrit la table de pièces voulue sur la ligne : retire celles qui n'y sont plus, joint les fichiers déposés
    async Task WriteAttachmentsAsync(DataSource source, ITableStore store, object key, TableValue wanted)
    {
        var current = AttachmentsOf(source, key);
        var rows = Rows(wanted).ToList();
        static string? Text(RecordValue r, string field) =>
            r.Type.FieldNames.Contains(field) && r.GetField(field) is StringValue s ? s.Value : null;
        var values = rows.Select(r => Text(r, "Value")).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var known = current.Select(a => AttachmentValue(source, key, a)).ToHashSet(StringComparer.Ordinal);
        _attachments.TryRemove((source.Name, key), out _);
        foreach (var a in current.Where(a => !values.Contains(AttachmentValue(source, key, a))))
            await store.DetachAsync(key, a.Id);
        foreach (var r in rows)
            if (Text(r, "Value") is { } value && !known.Contains(value) && _context.Blob?.Invoke(value) is { } file)
                await store.AttachAsync(key, Text(r, "Name") ?? Text(r, "DisplayName") ?? file.Name, file.ContentType, file.Content);
    }
}
