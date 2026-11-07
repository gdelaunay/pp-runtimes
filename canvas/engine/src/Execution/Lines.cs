// Lignes d'une table affichée (Items d'une galerie) : enregistrements, identités (Runtime.RowId) et positions, calculées une fois
using Microsoft.PowerFx.Types;

namespace PpCanvas.Execution;

sealed class Lines(Runtime runtime, List<RecordValue> records)
{
    string[]? _ids;
    Dictionary<string, int>? _positions;

    public List<RecordValue> Records { get; } = records;
    public int Count => Records.Count;
    public string[] Ids => _ids ??= [.. Records.Select(runtime.RowId)];

    // Identité de la ligne (1 = première) ; hors des lignes : null
    public string? IdAt(int row) => row >= 1 && row <= Count ? Ids[row - 1] : null;

    // Position de la première ligne de cette identité ; absente : 0
    public int IndexOf(string id)
    {
        if (_positions == null)
        {
            _positions = new(StringComparer.Ordinal);
            for (var i = 0; i < Ids.Length; i++) _positions.TryAdd(Ids[i], i + 1);
        }
        return _positions.GetValueOrDefault(id);
    }
}
