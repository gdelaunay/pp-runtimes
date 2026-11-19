// Délégation, comme dans Power Apps : sur une table Dataverse, Filter, LookUp, Search, Sort, SortByColumns, FirstN, First,
// CountRows, CountIf, et Sum, Average, Min, Max d'une colonne nombre, composés de l'intérieur vers l'extérieur
// (FirstN(Sort(Filter(T, …), …), n) : une requête ; Sum(Filter(T, …), Colonne) : un agrégat), sont exécutés par sa source
// (Data/TableQuery) ; ce qui ne se traduit pas est évalué par le moteur sur les lignes en cache (la limite de lignes de
// données de l'app au plus), et rien ne se compose après un nombre de lignes fixé (FirstN, LookUp, First). Conditions traduisibles : comparaison
// d'une colonne (texte, nombre, booléen, date, choix, guid, clé d'un lookup) à une valeur qui ne dépend pas de la ligne,
// IsBlank, StartsWith, in (texte contenu, liste de valeurs), And, Or, Not. Tri : colonnes texte, nombre, booléen, date, guid.
// Sur la table d'un connecteur tabulaire (liste SharePoint, table SQL Server, tableau Excel) : Filter, LookUp, Search, Sort,
// SortByColumns, FirstN, First, et Sum, Average, Min, Max, avec les fonctions de filtre, les agrégats et les tris que Studio a
// enregistrés comme ceux de la source et de chaque colonne (Model/Tabular) ; IsBlank, CountRows et CountIf jamais délégués
// (vérifié dans Power Apps).
// Réécriture de l'IR : l'appel délégué devient __Query(T, valeurs…) (LookUp(__Query(…), true, résultat?), First(__Query(…)))
// ou __Aggregate(T, valeurs…) ; les valeurs (sous-expressions indépendantes de la ligne) restent évaluées par le moteur.
// __Query rend une QueryTable, lue par pages.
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

    // Requête en construction sur une table : valeurs passées à l'exécution (et leur conversion au format de la source), requête
    // d'après ces valeurs ; Limited : nombre de lignes fixé ; Filtered : condition déjà posée
    sealed record Plan(IntermediateNode Table, DataSource Source, IReadOnlyList<IntermediateNode> Values,
        IReadOnlyList<Func<FormulaValue, object?>> Converters, Func<object?[], TableQuery> Query, bool Limited, bool Filtered = false);

    sealed class Rewriter(Runtime runtime) : RewritingIRVisitor<IntermediateNode, object?>
    {
        public override IntermediateNode Materialize(IntermediateNode result) => result;

        public override IntermediateNode Ret(IntermediateNode node) => node;

        public override IntermediateNode Visit(CallNode node, object? context)
        {
            var visited = base.Visit(node, context);
            if (visited is not CallNode call || call.Args.Count == 0 || PlanOf(call.Args[0]) is not { } plan) return visited;
            var builder = new Builder(runtime, plan, call.Scope);
            // Connecteur tabulaire : aucun comptage délégué
            var list = plan.Source.Tabular != null;
            switch (call.Function.Name)
            {
                case "Filter" when builder.Where(call.Args.Skip(1)):
                case "Search" when builder.Search([.. call.Args.Skip(1)]):
                case "Sort" when builder.Sort([.. call.Args.Skip(1)]):
                case "SortByColumns" when builder.SortByColumns([.. call.Args.Skip(1)]):
                case "FirstN" when builder.Top(call.Args.Count > 1 ? call.Args[1] : null):
                    return Query(builder.Plan);
                case "LookUp" when builder.Where(call.Args.Skip(1).Take(1)) && builder.Top(null):
                    var always = new LazyEvalNode(call.Args[1].IRContext, new BooleanLiteralNode(IRContext.NotInSource(FormulaType.Boolean), true));
                    return new CallNode(call.IRContext, call.Function, call.Scope, [Query(builder.Plan), always, .. call.Args.Skip(2)]);
                case "First" when builder.Top(null):
                    return new CallNode(call.IRContext, call.Function, [Query(builder.Plan)]);
                case "CountRows" when !list:
                    return Aggregated(call, plan, Aggregate.Count, null);
                case "CountIf" when !list && builder.Where(call.Args.Skip(1)):
                    return Aggregated(call, builder.Plan, Aggregate.Count, null);
                case "Sum" or "Average" or "Min" or "Max" when call.Args.Count == 2 && builder.Aggregable(call.Args[1], call.Function.Name) is { } column:
                    return Aggregated(call, plan, Enum.Parse<Aggregate>(call.Function.Name), column.Name);
                default:
                    return call;
            }
        }

        CallNode Query(Plan plan) => new(plan.Table.IRContext, new QueryFunction(plan, null, null), [plan.Table, .. plan.Values]);

        CallNode Aggregated(CallNode call, Plan plan, Aggregate aggregate, string? column) =>
            new(call.IRContext, new QueryFunction(plan, aggregate, column), [plan.Table, .. plan.Values]);

        // Table Dataverse (clé primaire connue), ou requête déléguée à laquelle composer
        Plan? PlanOf(IntermediateNode node) => node switch
        {
            CallNode { Function: QueryFunction { Aggregate: null } query } => query.Plan,
            ResolvedObjectNode { Value: NameSymbol table } when runtime.Source(table.Name) is { PrimaryKey: not null } source =>
                new Plan(node, source, [], [], _ => new TableQuery(null, [], null), false),
            _ => null,
        };
    }

    // Compose une étape au plan : conditions, recherche, tri et nombre de lignes de l'IR traduits en requête, d'après les colonnes
    // de la ligne (portée de l'appel) et les valeurs indépendantes de la ligne, lues par position à l'exécution
    sealed class Builder(Runtime runtime, Plan plan, ScopeSymbol? scope)
    {
        readonly List<IntermediateNode> _values = [.. plan.Values];
        readonly List<Func<FormulaValue, object?>> _converters = [.. plan.Converters];
        Func<object?[], TableQuery> _query = plan.Query;
        bool _limited = plan.Limited;
        bool _filtered = plan.Filtered;

        public Plan Plan => plan with { Values = _values, Converters = _converters, Query = _query, Limited = _limited, Filtered = _filtered };

        // Conditions ajoutées à celles de la requête : plusieurs en tout, si la source sait les combiner (and ; Excel : une seule)
        bool Combinable(int count) => !_filtered && count <= 1 || Allows("and");

        public bool Where(IEnumerable<IntermediateNode> predicates)
        {
            var conditions = predicates.Select(Condition).ToList();
            if (_limited || conditions.Any(c => c == null) || !Combinable(conditions.Count)) return false;
            _filtered |= conditions.Count > 0;
            Compose((query, values) => query with { Where = And(query.Where, [.. conditions.Select(c => c!(values))]) });
            return true;
        }

        // Search(T, texte, colonnes…) : texte contenu dans l'une des colonnes ; texte vide : toutes les lignes
        public bool Search(IReadOnlyList<IntermediateNode> args)
        {
            var columns = args.Skip(1).Select(a => a is TextLiteralNode name && Find(name.LiteralValue, ColumnType.Text) is { } c && Allows("contains", c) ? c : null).ToList();
            if (_limited || args.Count < 2 || columns.Any(c => c == null) || columns.Count > 1 && !Allows("or") || !Combinable(1)) return false;
            if (Value(args[0], v => (v as StringValue)?.Value ?? "") is not { } i) return false;
            _filtered = true;
            Compose((query, values) => values[i] is string { Length: > 0 } text
                ? query with { Where = And(query.Where, [new Any([.. columns.Select(c => new Contains(c!.Name, text))])]) }
                : query);
            return true;
        }

        // Sort(T, colonne, ordre?) : critère placé avant ceux de la table
        public bool Sort(IReadOnlyList<IntermediateNode> args)
        {
            if (_limited || args.Count is < 1 or > 2 || Sortable(Column(args[0])) is not { } column) return false;
            var order = args.Count > 1 ? Value(args[1], Descending) : null;
            if (args.Count > 1 && order == null) return false;
            Compose((query, values) => query with { OrderBy = [new Order(column.Name, order is { } o && (bool)values[o]!), .. query.OrderBy] });
            return true;
        }

        // SortByColumns(T, "colonne", ordre?, "colonne", ordre?…)
        public bool SortByColumns(IReadOnlyList<IntermediateNode> args)
        {
            var orders = new List<(Column Column, int? Order)>();
            for (var i = 0; i < args.Count; i++)
            {
                if (args[i] is not TextLiteralNode name || Sortable(Find(name.LiteralValue)) is not { } column) return false;
                int? order = null;
                if (i + 1 < args.Count && args[i + 1] is not TextLiteralNode && (order = Value(args[++i], Descending)) == null) return false;
                orders.Add((column, order));
            }
            if (_limited || orders.Count == 0) return false;
            Compose((query, values) => query with
            {
                OrderBy = [.. orders.Select(o => new Order(o.Column.Name, o.Order is { } i && (bool)values[i]!)), .. query.OrderBy],
            });
            return true;
        }

        // FirstN(T, n?), LookUp, First : nombre de lignes fixé
        public bool Top(IntermediateNode? count)
        {
            var n = count == null ? null : Value(count, v => v switch { NumberValue x => (int)x.Value, DecimalValue x => (int)x.Value, _ => 0 });
            if (count != null && n == null) return false;
            Compose((query, values) => query with { Top = Math.Min(query.Top ?? int.MaxValue, n is { } i ? (int)values[i]! : 1) });
            _limited = true;
            return true;
        }

        // Colonne nombre agrégée (Sum, Average, Min, Max), si le nombre de lignes n'est pas fixé et que la source sait l'agréger
        public Column? Aggregable(IntermediateNode node, string function) =>
            !_limited && Column(node) is { Type: ColumnType.Number } column && Allows(function.ToLowerInvariant(), column) ? column : null;

        // Étape appliquée à la requête des étapes précédentes
        void Compose(Func<TableQuery, object?[], TableQuery> step)
        {
            var previous = _query;
            _query = values => step(previous(values), values);
        }

        static Condition And(Condition? where, IReadOnlyList<Condition> conditions) =>
            where == null && conditions.Count == 1 ? conditions[0] : new All([.. where == null ? [] : new[] { where }, .. conditions]);

        Func<object?[], Condition>? Condition(IntermediateNode node)
        {
            switch (node)
            {
                case LazyEvalNode lazy:
                    return Condition(lazy.Child);
                case CallNode { Function.Name: "And" or "Or" } call:
                    var parts = call.Args.Select(Condition).ToList();
                    if (parts.Any(p => p == null) || !Allows(call.Function.Name.ToLowerInvariant())) return null;
                    return call.Function.Name == "And"
                        ? values => new All([.. parts.Select(p => p!(values))])
                        : values => new Any([.. parts.Select(p => p!(values))]);
                case CallNode { Function.Name: "Not", Args: [var arg] }:
                    return Condition(arg) is { } inner && Allows("not") ? values => new Not(inner(values)) : null;
                case CallNode { Function.Name: "IsBlank", Args: [var arg] } when Column(arg) is { } column && Allows("isblank", column):
                    return _ => new Comparison(column.Name, Op.Eq, null);
                case CallNode { Function.Name: "StartsWith", Args: [var text, var prefix] }
                    when Column(text) is { Type: ColumnType.Text } column && Allows("startswith", column) && Value(prefix, column) is { } i:
                    return values => new StartsWith(column.Name, values[i] as string ?? "");
                // "texte" in Colonne : texte contenu
                case IRBinaryOpNode { Op: BinaryOpKind.InText } binary
                    when Column(binary.Right) is { Type: ColumnType.Text } column && Allows("contains", column) && Value(binary.Left, column) is { } i:
                    return values => new Contains(column.Name, values[i] as string ?? "");
                // Colonne in [valeurs] : l'une des valeurs ; aucune : aucune ligne
                case IRBinaryOpNode { Op: BinaryOpKind.InScalarTable } binary when Column(binary.Left) is { } column
                    && Allows("or") && Allows("eq", column) && Value(binary.Right, v => v is TableValue t ? Rows(t).Select(r => Raw(column, r.Fields.First().Value)).ToList() : null)
                        is { } i:
                    return values => new Any([.. ((IEnumerable<object?>?)values[i] ?? []).Select(v => new Comparison(column.Name, Op.Eq, v))]);
                case IRBinaryOpNode binary when Operator(binary.Op) is { } op:
                    if (Column(binary.Left) is { } left && Allows(op.ToString().ToLowerInvariant(), left) && Value(binary.Right, left) is { } r)
                        return values => new Comparison(left.Name, op, values[r]);
                    if (Column(binary.Right) is { } right && Allows(Flip(op).ToString().ToLowerInvariant(), right) && Value(binary.Left, right) is { } l)
                        return values => new Comparison(right.Name, Flip(op), values[l]);
                    return null;
                default:
                    return null;
            }
        }

        // Colonne délégable de la ligne : champ de la portée, ou clé de la ligne visée par un lookup
        Column? Column(IntermediateNode node) => node switch
        {
            LazyEvalNode lazy => Column(lazy.Child),
            ScopeAccessNode { Value: ScopeAccessSymbol s } when s.Parent == scope =>
                Find(s.Name.Value, ColumnType.Text, ColumnType.Number, ColumnType.Boolean, ColumnType.Date, ColumnType.DateTime, ColumnType.Choice, ColumnType.Guid),
            RecordFieldAccessNode { From: ScopeAccessNode { Value: ScopeAccessSymbol s }, Field: var field } when s.Parent == scope =>
                Find(s.Name.Value, ColumnType.Lookup) is { Targets: [var t] } lookup && runtime.SourceOf(t)?.PrimaryKey == field.Value ? lookup : null,
            _ => null,
        };

        Column? Find(string name, params ColumnType[] types) =>
            plan.Source.Columns!.FirstOrDefault(c => c.Name == name && (types.Length == 0 || types.Contains(c.Type)));

        // Fonction de filtre exécutée par la source : toutes pour Dataverse (types des colonnes vérifiés ci-dessus), celles des
        // capacités pour une liste, sur la source et sur la colonne ; IsBlank jamais délégué sur une liste
        bool Allows(string function, Column? column = null) => plan.Source.Tabular is not { } list
            || list.Functions.Contains(function) && (column == null || list.Filters.GetValueOrDefault(column.Name)?.Contains(function) == true);

        // Choix Dataverse : trié par la source sur la valeur de l'option, pas le libellé (relevé : $orderby sur la colonne)
        Column? Sortable(Column? column) => (column?.Type is ColumnType.Text or ColumnType.Number or ColumnType.Boolean or ColumnType.Date or ColumnType.DateTime or ColumnType.Guid
            || column?.Type == ColumnType.Choice && plan.Source.Tabular == null)
            && plan.Source.Tabular?.Sortable.Contains(column!.Name) != false ? column : null;

        static object Descending(FormulaValue order) =>
            string.Equals(order is OptionSetValue o ? o.Option : (order as StringValue)?.Value, "Descending", StringComparison.OrdinalIgnoreCase);

        int? Value(IntermediateNode node, Column column) => Value(node, v => Raw(column, v));

        // Position de la valeur, si elle ne dépend pas de la ligne
        int? Value(IntermediateNode node, Func<FormulaValue, object?> convert)
        {
            var uses = new ScopeUse(scope);
            node.Accept(uses, null);
            if (uses.Found) return null;
            _values.Add(node);
            _converters.Add(convert);
            return _values.Count - 1;
        }

        object? Raw(Column column, FormulaValue value) => value is GuidValue g && column.Type == ColumnType.Lookup ? g.Value : runtime.Raw(column, value);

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
    sealed class ScopeUse(ScopeSymbol? scope) : RewritingIRVisitor<IntermediateNode, object?>
    {
        public bool Found { get; private set; }

        public override IntermediateNode Materialize(IntermediateNode result) => result;

        public override IntermediateNode Ret(IntermediateNode node) => node;

        public override IntermediateNode Visit(ScopeAccessNode node, object? context)
        {
            if (scope != null && (node.Value is ScopeAccessSymbol s ? s.Parent == scope : node.Value == scope)) Found = true;
            return node;
        }
    }

    // __Query(T, valeurs…) : lignes de la requête, lues dans la source de T ; __Aggregate : leur agrégat
    sealed class QueryFunction(Plan plan, Aggregate? aggregate, string? column)
        : BuiltinFunction(aggregate == null ? "__Query" : "__Aggregate", _ => "__Query", FunctionCategories.Table,
            aggregate == null ? DType.EmptyTable : DType.Number, 0, 1, int.MaxValue),
          IFunctionInvoker
    {
        public Plan Plan => plan;

        public Aggregate? Aggregate => aggregate;

        public override bool IsSelfContained => true;

        public override IEnumerable<TexlStrings.StringGetter[]> GetSignatures() { yield break; }

        public async Task<FormulaValue> InvokeAsync(FunctionInvokeInfo info, CancellationToken cancel)
        {
            if (info.Args[0] is not SourceTable table) return Error(T($"{Name} : table Dataverse attendue"), info.ReturnType);
            var query = plan.Query([.. plan.Converters.Select((convert, i) => convert(info.Args[i + 1]))]);
            return aggregate is { } a ? await table.AggregateAsync(query, a, column, info.ReturnType) : await table.QueryAsync(query);
        }
    }

    // Lignes d'une requête déléguée, lues dans la source par pages de PageSize, à la demande, comme le player : une galerie en
    // charge autant qu'elle en affiche (LoadAsync, sans plafond), toute autre lecture (Rows) les premières jusqu'à la limite
    // de lignes de données de l'app ; nombre de lignes fixé (FirstN) : toutes. Refus de la source : plus de lignes, et
    // l'erreur à la suite de Rows
    sealed class QueryTable(Runtime runtime, SourceTable table, TableQuery query) : TableValue(table.Type.ToRecord())
    {
        readonly List<RecordValue> _rows = [];
        string? _next;
        bool _done;
        ErrorValue? _error;

        public IReadOnlyList<RecordValue> Loaded => _rows;

        // Lignes restant à lire dans la source
        public bool More => !_done;

        public async Task<ErrorValue?> LoadAsync(int count)
        {
            while (!_done && _rows.Count < count)
            {
                var (rows, next, error) = await table.PageAsync(query, PageSize, _next);
                _rows.AddRange(rows);
                (_next, _done, _error) = (next, next == null, error);
            }
            return _error;
        }

        public override IEnumerable<DValue<RecordValue>> Rows
        {
            get
            {
                var limit = query.Top == null ? runtime._app.Data.RowLimit : int.MaxValue;
                var error = LoadAsync(limit).GetAwaiter().GetResult();
                return [.. _rows.Take(limit).Select(DValue<RecordValue>.Of), .. error == null ? [] : new[] { DValue<RecordValue>.Of(error) }];
            }
        }
    }
}
