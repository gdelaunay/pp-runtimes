// Fonctions de tables absentes du moteur. Modifications (collections et tables Dataverse) : Remove (le sien refuse une table
// de lignes et RemoveFlags.All), RemoveIf, UpdateIf, Update ; conditions et changements sont évalués sur toutes les lignes
// avant la première écriture, les écritures passent par la table (Remove, Patch : ligne retrouvée par sa clé dans une table
// Dataverse, par le record entier dans une collection). UpdateIf écrit chaque ligne, même après un échec, et rend les erreurs
// de toutes les lignes (vérifié dans Power Apps). Regroupement : GroupBy, Ungroup.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.IR;
using Microsoft.PowerFx.Types;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Remove(T, ligne1, ligne2…, RemoveFlags.All?), Remove(T, table, RemoveFlags.All?)
    static Task<FormulaValue> RemoveAsync(TableValue table, IEnumerable<FormulaValue> args) =>
        RemoveRowsAsync(table, [.. args.SelectMany(a => a switch { TableValue rows => Rows(rows), RecordValue row => [row], _ => [] })],
            args.LastOrDefault() is OptionSetValue { Option: "All" });

    // RemoveIf(T, c1, c2…) : lignes dont toutes les conditions sont vraies
    static async Task<FormulaValue> RemoveIfAsync(TableValue table, IEnumerable<FormulaValue> conditions)
    {
        var removed = new List<RecordValue>();
        foreach (var row in Rows(table))
        {
            var match = true;
            foreach (var condition in conditions)
            {
                var value = await InRow(condition, row);
                if (value is ErrorValue) return value;
                if (value is BooleanValue { Value: true }) continue;
                match = false;
                break;
            }
            if (match) removed.Add(row);
        }
        return await RemoveRowsAsync(table, removed, all: false);
    }

    // Lignes retirées une à une : deux copies identiques d'une collection ne sont retirées qu'une fois par appel de la table.
    // Ligne introuvable : erreur NotFound (table Dataverse), les lignes précédentes restent retirées
    static async Task<FormulaValue> RemoveRowsAsync(TableValue table, List<RecordValue> rows, bool all)
    {
        foreach (var row in rows)
            if (await table.RemoveAsync([row], all, CancellationToken.None) is { IsError: true } failed) return failed.Error;
        return table;
    }

    // UpdateIf(T, c1, changes1, c2, changes2…) : changements de la première condition vraie, évalués dans la ligne
    async Task<FormulaValue> UpdateIfAsync(TableValue table, IReadOnlyList<FormulaValue> pairs, FormulaType returnType)
    {
        var updates = new List<(RecordValue Row, RecordValue Changes)>();
        foreach (var row in Rows(table))
            for (var i = 0; i + 1 < pairs.Count; i += 2)
            {
                var condition = await InRow(pairs[i], row);
                if (condition is ErrorValue) return condition;
                if (condition is not BooleanValue { Value: true }) continue;
                switch (await InRow(pairs[i + 1], row))
                {
                    case RecordValue changes:
                        updates.Add((row, changes));
                        break;
                    case ErrorValue error:
                        return error;
                    default:
                        return Error(T($"UpdateIf : changements attendus en record"), returnType);
                }
                break;
            }
        var errors = new List<ExpressionError>();
        foreach (var (row, changes) in updates)
            if (await table.PatchAsync(row, changes, CancellationToken.None) is { IsError: true } failed) errors.AddRange(failed.Error.Errors);
        return errors.Count == 0 ? table : FormulaValue.NewError(errors, returnType);
    }

    // Update(T, ancien, nouveau, RemoveFlags.All?) : ligne remplacée en entier, colonnes absentes du nouveau record vides ;
    // dans Dataverse, rejetée si une colonne requise est vide (clé et propriétaire compris). RemoveFlags.All : toutes les copies
    // de la ligne (collections ; une ligne Dataverse est unique). Ligne introuvable dans une collection : rien, sans erreur
    // (vérifié dans Power Apps avec Galerie.Selected, qui porte aussi les contrôles du modèle)
    async Task<FormulaValue> UpdateAsync(TableValue table, RecordValue old, RecordValue replacement, bool all)
    {
        if (table is not SourceTable && !Rows(table).Any(r => Same(old, r))) return table;
        var record = Conform(replacement, table.Type.ToRecord());
        if (table is SourceTable { Source: { Tabular: null, Columns: not null } source } && RejectMissing(source, record, old) is { } missing)
            return missing;
        var copies = all && table is not SourceTable ? Rows(table).Count(r => Same(old, r)) : 1;
        for (var i = 0; i < copies; i++)
            if (await table.PatchAsync(old, record, CancellationToken.None) is { IsError: true } failed) return failed.Error;
        return table;
    }

    // GroupBy(T, c1…, g) : une ligne par valeur distincte de c1… (comparées comme Same), dans l'ordre de première apparition ;
    // g : lignes du groupe, sans c1…. Colonnes d'après le type du résultat (noms logiques)
    static TableValue GroupBy(TableValue table, string group, TableType type)
    {
        var record = type.ToRecord();
        var inner = ((TableType)record.GetFieldType(group)).ToRecord();
        var columns = record.FieldNames.Where(n => n != group).ToList();
        var groups = new List<(RecordValue Key, List<RecordValue> Rows)>();
        foreach (var row in Rows(table))
        {
            var key = FormulaValue.NewRecordFromFields(columns.Select(c => new NamedValue(c, row.GetField(c))));
            if (groups.FindIndex(g => Same(g.Key, key)) is var i and >= 0) groups[i].Rows.Add(row);
            else groups.Add((key, [row]));
        }
        return FormulaValue.NewTable(record, groups.Select(g => FormulaValue.NewRecordFromFields(record,
            [.. g.Key.Fields, new NamedValue(group, FormulaValue.NewTable(inner, g.Rows.Select(r => Conform(r, inner))))])));
    }

    // Ungroup(T, g) : une ligne par ligne de g, avec les autres colonnes de T, qui l'emportent sur celles de g ; g vide : aucune ligne
    static TableValue Ungroup(TableValue table, string group, TableType type)
    {
        var record = type.ToRecord();
        return FormulaValue.NewTable(record, Rows(table).SelectMany(row => Rows(row.GetField(group) as TableValue).Select(inner =>
        {
            var outer = row.Fields.Where(f => f.Name != group).ToList();
            return Conform(FormulaValue.NewRecordFromFields(outer.Concat(inner.Fields.Where(f => outer.All(o => o.Name != f.Name)))), record);
        })));
    }

    // Collection : ligne à modifier ou retirer retrouvée par Same (le moteur compare tous les champs et échoue sur une colonne
    // table : « Field value not supported »). Remove : première copie de chaque ligne, toutes avec RemoveFlags.All ; ligne
    // introuvable : erreur NotFound (message de la bannière de Studio, relevé dans Power Apps). Patch d'une ligne introuvable :
    // les seuls changements sont ajoutés, comme dans Studio (le moteur le fait). Toute écriture invalide sa variable (atom,
    // Runtime.Recalc)
    sealed class Collection(Runtime runtime, string atom, RecordType type, IEnumerable<RecordValue> rows)
        : InMemoryTableValue(IRContext.NotInSource(type.ToTable()), rows.Select(DValue<RecordValue>.Of))
    {
        public Collection Copy(string variable) => new(runtime, variable, Type.ToRecord(), Rows.Where(r => r.IsValue).Select(r => r.Value));

        int IndexOf(RecordValue record) =>
            Enumerable.Range(0, _sourceMutableIndex.Count).FirstOrDefault(i => _sourceMutableIndex[i].IsValue && Same(record, _sourceMutableIndex[i].Value), -1);

        public override Task<DValue<RecordValue>> AppendAsync(RecordValue record, CancellationToken cancel)
        {
            runtime.Invalidate(atom);
            return base.AppendAsync(record, cancel);
        }

        public override Task<DValue<RecordValue>> PatchCoreAsync(RecordValue baseRecord, RecordValue changeRecord, CancellationToken cancel)
        {
            runtime.CollectionOp(atom);
            return base.PatchCoreAsync(baseRecord, changeRecord, cancel);
        }

        public override Task<DValue<BooleanValue>> ClearAsync(CancellationToken cancel)
        {
            runtime.CollectionOp(atom);
            return base.ClearAsync(cancel);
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

        public override Task<DValue<BooleanValue>> RemoveAsync(IEnumerable<FormulaValue> recordsToRemove, bool all, CancellationToken cancel)
        {
            var removed = false;
            foreach (var record in recordsToRemove.OfType<RecordValue>())
            {
                if (IndexOf(record) < 0)
                    return Task.FromResult(DValue<BooleanValue>.Of(FormulaValue.NewError(new ExpressionError
                        { Kind = ErrorKind.NotFound, Message = "L'enregistrement spécifié est introuvable." })));
                do { _sourceMutableIndex.RemoveAt(IndexOf(record)); removed = true; }
                while (all && IndexOf(record) >= 0);
            }
            // Une écriture en échec (ligne introuvable, rendue plus haut) ne compte pas comme opération
            if (removed) runtime.CollectionOp(atom);
            return Task.FromResult(DValue<BooleanValue>.Of(FormulaValue.New(true)));
        }

        public override bool TryShallowCopy(out FormulaValue copy)
        {
            copy = Copy(atom);
            return true;
        }
    }

    // Argument évalué par ligne (L de CanvasLibrary), dans la portée de la ligne
    static ValueTask<FormulaValue> InRow(FormulaValue argument, RecordValue row) =>
        argument is LambdaFormulaValue lambda
            ? lambda.EvalInRowScopeAsync(lambda._context.NewScope(lambda._context.SymbolContext.WithScopeValues(row)))
            : ValueTask.FromResult(argument);
}
