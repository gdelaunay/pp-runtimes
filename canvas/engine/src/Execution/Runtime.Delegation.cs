// Délégation, comme dans Power Apps : Filter(T, conditions…) et LookUp(T, condition, résultat?) sur une table Dataverse dont
// toutes les conditions se traduisent en requête (Data/TableQuery) sont exécutés par sa source ; le reste est évalué par le
// moteur sur les lignes en cache (ITableStore.MaxRows au plus). Traduisible : comparaison d'une colonne (texte, nombre,
// booléen, date, choix, guid, clé d'un lookup) à une valeur qui ne dépend pas de la ligne, IsBlank, StartsWith, And, Or, Not.
// Réécriture de l'IR : Filter → __Query(T, valeurs…), LookUp → LookUp(__Query(T, valeurs…), true, résultat?) ; les valeurs
// (sous-expressions indépendantes de la ligne) restent évaluées par le moteur, puis passées à la requête.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Core.Functions;
using Microsoft.PowerFx.Core.IR;
using Microsoft.PowerFx.Core.IR.Nodes;
using Microsoft.PowerFx.Core.IR.Symbols;
using Microsoft.PowerFx.Core.Localization;
using Microsoft.PowerFx.Core.Types;
using Microsoft.PowerFx.Functions;
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Model;
using CallNode = Microsoft.PowerFx.Core.IR.Nodes.CallNode;
using IRBinaryOpNode = Microsoft.PowerFx.Core.IR.Nodes.BinaryOpNode;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    sealed class Delegation(Runtime runtime) : IRTransform("délégation")
    {
        public override IntermediateNode Transform(IntermediateNode node, ICollection<ExpressionError> errors) =>
            node.Accept(new Rewriter(runtime), null);
    }

    sealed class Rewriter(Runtime runtime) : RewritingIRVisitor<IntermediateNode, object?>
    {
        public override IntermediateNode Materialize(IntermediateNode result) => result;

        public override IntermediateNode Ret(IntermediateNode node) => node;

        public override IntermediateNode Visit(CallNode node, object? context)
        {
            var visited = base.Visit(node, context);
            if (visited is not CallNode call || call.Function.Name is not ("Filter" or "LookUp")
                || call.Args[0] is not ResolvedObjectNode { Value: NameSymbol table }
                || runtime.Source(table.Name) is not { PrimaryKey: not null } source)
                return visited;
            var lookUp = call.Function.Name == "LookUp";
            var predicates = lookUp ? call.Args.Skip(1).Take(1) : call.Args.Skip(1);
            var translator = new Translator(source, call.Scope, runtime.SourceOf);
            var conditions = predicates.Select(translator.Translate).ToList();
            if (conditions.Any(c => c == null)) return call;
            var where = conditions.Count == 1 ? conditions[0]! : values => new All([.. conditions.Select(c => c!(values))]);
            var function = new QueryFunction(runtime, where, translator.Columns, lookUp ? 1 : ITableStore.MaxRows);
            var query = new CallNode(call.Args[0].IRContext, function, [call.Args[0], .. translator.Values]);
            if (!lookUp) return query;
            var always = new LazyEvalNode(call.Args[1].IRContext, new BooleanLiteralNode(IRContext.NotInSource(FormulaType.Boolean), true));
            return new CallNode(call.IRContext, call.Function, call.Scope, [query, always, .. call.Args.Skip(2)]);
        }
    }

    // Condition de l'IR vers la requête : colonnes de la ligne (portée de l'appel) et valeurs indépendantes de la ligne,
    // rangées dans Values (Columns : colonne comparée à chacune), lues par position à l'exécution
    sealed class Translator(DataSource source, ScopeSymbol scope, Func<string, DataSource?> target)
    {
        public List<IntermediateNode> Values { get; } = [];
        public List<Column> Columns { get; } = [];

        public Func<object?[], Condition>? Translate(IntermediateNode node)
        {
            switch (node)
            {
                case LazyEvalNode lazy:
                    return Translate(lazy.Child);
                case CallNode { Function.Name: "And" or "Or" } call:
                    var parts = call.Args.Select(Translate).ToList();
                    if (parts.Any(p => p == null)) return null;
                    return call.Function.Name == "And"
                        ? values => new All([.. parts.Select(p => p!(values))])
                        : values => new Any([.. parts.Select(p => p!(values))]);
                case CallNode { Function.Name: "Not", Args: [var arg] }:
                    return Translate(arg) is { } inner ? values => new Not(inner(values)) : null;
                case CallNode { Function.Name: "IsBlank", Args: [var arg] } when Column(arg) is { } column:
                    return _ => new Comparison(column.Name, Op.Eq, null);
                case CallNode { Function.Name: "StartsWith", Args: [var text, var prefix] }
                    when Column(text) is { Type: "Text" } column && Value(prefix, column) is { } i:
                    return values => new StartsWith(column.Name, values[i] as string ?? "");
                case IRBinaryOpNode binary when Operator(binary.Op) is { } op:
                    if (Column(binary.Left) is { } left && Value(binary.Right, left) is { } r)
                        return values => new Comparison(left.Name, op, values[r]);
                    if (Column(binary.Right) is { } right && Value(binary.Left, right) is { } l)
                        return values => new Comparison(right.Name, Flip(op), values[l]);
                    return null;
                default:
                    return null;
            }
        }

        // Colonne délégable de la ligne : champ de la portée, ou clé de la ligne visée par un lookup
        Column? Column(IntermediateNode node) => node switch
        {
            ScopeAccessNode { Value: ScopeAccessSymbol s } when s.Parent == scope => source.Columns!.FirstOrDefault(c =>
                c.Name == s.Name.Value && c.Type is "Text" or "Number" or "Boolean" or "Date" or "DateTime" or "Choice" or "Guid"),
            RecordFieldAccessNode { From: ScopeAccessNode { Value: ScopeAccessSymbol s }, Field: var field } when s.Parent == scope =>
                source.Columns!.FirstOrDefault(c => c.Name == s.Name.Value && c.Type == "Lookup" && Key(c) == field.Value),
            _ => null,
        };

        string? Key(Column lookup) => lookup.Targets is [var t] ? target(t)?.PrimaryKey : null;

        // Position de la valeur, si elle ne dépend pas de la ligne
        int? Value(IntermediateNode node, Column column)
        {
            var uses = new ScopeUse(scope);
            node.Accept(uses, null);
            if (uses.Found) return null;
            Values.Add(node);
            Columns.Add(column);
            return Values.Count - 1;
        }

        static Op? Operator(BinaryOpKind kind) => kind.ToString() switch
        {
            var k when k.StartsWith("Eq") && k is not ("EqNull" or "EqNullUntyped" or "EqPolymorphic") => Op.Eq,
            var k when k.StartsWith("Neq") && k is not ("NeqNull" or "NeqNullUntyped" or "NeqPolymorphic") => Op.Ne,
            "LtNumbers" or "LtDecimals" or "LtDate" or "LtDateTime" => Op.Lt,
            "LeqNumbers" or "LeqDecimals" or "LeqDate" or "LeqDateTime" => Op.Le,
            "GtNumbers" or "GtDecimals" or "GtDate" or "GtDateTime" => Op.Gt,
            "GeqNumbers" or "GeqDecimals" or "GeqDate" or "GeqDateTime" => Op.Ge,
            _ => null,
        };

        static Op Flip(Op op) => op switch { Op.Lt => Op.Gt, Op.Le => Op.Ge, Op.Gt => Op.Lt, Op.Ge => Op.Le, _ => op };
    }

    // Une sous-expression lit-elle la ligne de la portée ?
    sealed class ScopeUse(ScopeSymbol scope) : RewritingIRVisitor<IntermediateNode, object?>
    {
        public bool Found { get; private set; }

        public override IntermediateNode Materialize(IntermediateNode result) => result;

        public override IntermediateNode Ret(IntermediateNode node) => node;

        public override IntermediateNode Visit(ScopeAccessNode node, object? context)
        {
            if (node.Value is ScopeAccessSymbol s ? s.Parent == scope : node.Value == scope) Found = true;
            return node;
        }
    }

    // __Query(T, valeurs…) : lignes de la requête, lues dans la source de T
    sealed class QueryFunction(Runtime runtime, Func<object?[], Condition> where, IReadOnlyList<Column> columns, int top)
        : BuiltinFunction("__Query", _ => "__Query", FunctionCategories.Table, DType.EmptyTable, 0, 1, int.MaxValue), IFunctionInvoker
    {
        public override bool IsSelfContained => true;

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield break; }

        public async Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel)
        {
            if (info.Args[0] is not DataverseTable table) return Error("__Query : table Dataverse attendue", info.ReturnType);
            var values = new object?[columns.Count];
            for (var i = 0; i < values.Length; i++)
                values[i] = info.Args[i + 1] is GuidValue g && columns[i].Type == "Lookup" ? g.Value : runtime.Raw(columns[i], info.Args[i + 1]);
            return await table.QueryAsync(new TableQuery(where(values), top));
        }
    }
}
