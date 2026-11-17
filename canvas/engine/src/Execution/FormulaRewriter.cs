// Réécritures d'une formule avant son exécution par le moteur standard, pour ce que Studio accepte et pas lui :
// - Self et Parent → nom du contrôle ;
// - SetProperty(Ctrl.Prop, v) → SetProperty("Ctrl.Prop", v) (la cible doit rester un nom, pas une valeur) ;
// - Set(v, x) → __Set("v", x) (record aux champs différents accepté, comme Studio) ;
// - Filter(T, c1, c2) → Filter(T, (c1) && (c2)) (une seule condition pour le moteur) ;
// - Choices(T.Col) → Choices(ShowColumns(T, Col)) (T.Col refusé par le moteur en Power Fx 1.0) ;
// - Patch, Collect, Update, UpdateIf sur une table Dataverse → __Track("T", "Patch", …) (erreurs pour Errors et la notification, avec le
//   nom de fonction de Studio : Patch pour UpdateIf ; le Remove d'une ligne introuvable n'y figure pas, vérifié dans Power Apps) ;
// - Patch(T, Galerie.Selected, …), Collect(T, Galerie.Selected…) → Galerie.__Row (Selected porte aussi les contrôles du
//   modèle : Studio retrouve ou ajoute la ligne, le moteur refuse ces colonnes ; vérifié dans Power Apps) ; Collect dans une
//   collection qui a les colonnes des contrôles → Galerie.__Copy (valeurs des contrôles copiées) ;
// - Validate(T, ligne, {c2: …, c1: …}) → __Validate(T, ligne, {…}, "c2", "c1") (Studio vérifie les changements dans l'ordre
//   écrit, que le record ne garde pas) ;
// - comparaison de contrôles ou d'écrans (App.ActiveScreen = Ecran1, acceptée par Studio) → comparaison de leurs noms.
using Microsoft.PowerFx;
using Microsoft.PowerFx.Syntax;
using PpCanvas.Model;

namespace PpCanvas.Execution;

// Noms de l'app utiles aux réécritures : éléments (contrôles, écrans), tables Dataverse, variables globales
sealed record RewriteNames(Func<string, bool> IsElement, Func<string, bool> IsTable, Func<string, bool> IsGlobal, Func<string, bool> IsGallery,
    Func<string, string, bool> HoldsControls);

static class FormulaRewriter
{
    public static string Rewrite(Engine engine, string text, ParserOptions options, Element? owner, RewriteNames names)
    {
        var parse = engine.Parse(text, options);
        var visitor = new Collector();
        parse.Root.Accept(visitor);
        var edits = new List<(Span Span, string Text)>();
        var compared = new HashSet<TexlNode>();
        foreach (var comparison in visitor.Comparisons)
        {
            if (!IsControl(comparison.Left, names) || !IsControl(comparison.Right, names)) continue;
            foreach (var operand in new[] { comparison.Left, comparison.Right })
            {
                compared.Add(operand);
                edits.Add((operand.GetCompleteSpan(), operand switch
                {
                    FirstNameNode f => Quote(f.Ident.Name.Value),
                    SelfNode => Quote(owner?.Name ?? ""),
                    ParentNode => Quote(owner?.Parent ?? ""),
                    _ => "App.ActiveScreen.Name",
                }));
            }
        }
        foreach (var node in visitor.Self)
            if (owner != null && !compared.Contains(node)) edits.Add((node.GetCompleteSpan(), owner.Name));
        foreach (var node in visitor.Parent)
            if (owner?.Parent != null && !compared.Contains(node)) edits.Add((node.GetCompleteSpan(), owner.Parent));
        foreach (var target in visitor.SetPropertyTargets)
            edits.Add((target.GetCompleteSpan(), Quote($"{target.Left}.{target.Right.Name.Value}")));
        // Insertions seulement : les réécritures à l'intérieur de l'appel restent valables
        foreach (var (call, source) in visitor.Writes.Where(w => names.IsTable(w.Source)))
        {
            var span = call.GetCompleteSpan();
            var function = call.Head.Name.Value == "UpdateIf" ? "Patch" : call.Head.Name.Value;
            edits.Add((new Span(span.Min, span.Min), $"__Track({Quote(source)}, {Quote(function)}, "));
            edits.Add((new Span(span.Lim, span.Lim), ")"));
        }
        foreach (var (selected, target) in visitor.SelectedRows)
            if (((FirstNameNode)selected.Left).Ident.Name.Value is var gallery && names.IsGallery(gallery))
                edits.Add((selected.Right.Token.Span, target != null && names.HoldsControls(target, gallery) ? "__Copy" : "__Row"));
        foreach (var column in visitor.ChoicesColumns)
        {
            var left = column.Left.GetCompleteSpan();
            var right = column.Right.Token.Span;
            edits.Add((column.GetCompleteSpan(), $"ShowColumns({text[left.Min..left.Lim]}, {text[right.Min..right.Lim]})"));
        }
        foreach (var (head, variable) in visitor.SetTargets.Where(t => names.IsGlobal(t.Variable.Ident.Name.Value)))
        {
            edits.Add((head.Token.Span, "__Set"));
            edits.Add((variable.GetCompleteSpan(), Quote(variable.Ident.Name.Value)));
        }
        foreach (var (head, changes) in visitor.ValidateChanges)
        {
            edits.Add((head.Token.Span, "__Validate"));
            var end = changes.GetCompleteSpan().Lim;
            edits.Add((new Span(end, end), string.Concat(changes.Ids.Select(id => $", {Quote(id.Name.Value)}"))));
        }
        foreach (var conditions in visitor.FilterConditions)
        {
            var spans = conditions.Select(c => c.GetCompleteSpan()).ToList();
            edits.Add((new Span(spans[0].Min, spans[0].Min), "("));
            for (var i = 1; i < spans.Count; i++) edits.Add((new Span(spans[i - 1].Lim, spans[i].Min), ") && ("));
            edits.Add((new Span(spans[^1].Lim, spans[^1].Lim), ")"));
        }
        // De la fin vers le début ; à même position, le remplacement avant l'insertion
        foreach (var (span, replacement) in edits.OrderByDescending(e => e.Span.Min).ThenByDescending(e => e.Span.Lim))
            text = text[..span.Min] + replacement + text[span.Lim..];
        return text;
    }

    static string Quote(string name) => $"\"{name.Replace("\"", "\"\"")}\"";

    // Référence à un contrôle ou un écran : nom d'un élément, App.ActiveScreen, Self, Parent
    static bool IsControl(TexlNode n, RewriteNames names) =>
        n is SelfNode or ParentNode
        || n is FirstNameNode f && names.IsElement(f.Ident.Name.Value)
        || n is DottedNameNode { Left: FirstNameNode { Ident.Name.Value: "App" }, Right.Name.Value: "ActiveScreen" };

    sealed class Collector : IdentityTexlVisitor
    {
        public readonly List<SelfNode> Self = [];
        public readonly List<ParentNode> Parent = [];
        public readonly List<DottedNameNode> SetPropertyTargets = [];
        public readonly List<TexlNode[]> FilterConditions = [];
        public readonly List<(Identifier Head, FirstNameNode Variable)> SetTargets = [];
        public readonly List<DottedNameNode> ChoicesColumns = [];
        public readonly List<(CallNode Call, string Source)> Writes = [];
        public readonly List<BinaryOpNode> Comparisons = [];
        public readonly List<(DottedNameNode Selected, string? CollectTarget)> SelectedRows = [];
        public readonly List<(Identifier Head, RecordNode Changes)> ValidateChanges = [];
        public override void Visit(SelfNode node) => Self.Add(node);
        public override void Visit(ParentNode node) => Parent.Add(node);

        public override bool PreVisit(BinaryOpNode node)
        {
            if (node.Op is BinaryOp.Equal or BinaryOp.NotEqual) Comparisons.Add(node);
            return true;
        }

        public override bool PreVisit(CallNode node)
        {
            var name = node.Head.Name.Value;
            var root = node.Head.Namespace.IsRoot;
            var args = node.Args.ChildNodes;
            if (name == "SetProperty" && args is [DottedNameNode { Left: FirstNameNode } target, ..])
                SetPropertyTargets.Add(target);
            if (name is "Patch" or "Collect" or "Update" or "UpdateIf" && root && args is [FirstNameNode source, ..])
                Writes.Add((node, source.Ident.Name.Value));
            if (name == "Patch" && root && args is [_, DottedNameNode { Left: FirstNameNode, Right.Name.Value: "Selected" } patchBase, ..])
                SelectedRows.Add((patchBase, null));
            if (name == "Collect" && root && args is [FirstNameNode collection, ..])
                SelectedRows.AddRange(args.Skip(1).OfType<DottedNameNode>().Where(a => a is { Left: FirstNameNode, Right.Name.Value: "Selected" })
                    .Select(a => (a, (string?)collection.Ident.Name.Value)));
            if (name == "Choices" && args is [DottedNameNode choiceColumn, ..])
                ChoicesColumns.Add(choiceColumn);
            if (name == "Set" && root && args is [FirstNameNode variable, _])
                SetTargets.Add((node.Head, variable));
            if (name == "Validate" && root && args is [_, _, RecordNode { Count: > 1 } changes])
                ValidateChanges.Add((node.Head, changes));
            if (name == "Filter" && args.Count > 2)
                FilterConditions.Add([.. args.Skip(1)]);
            return true;
        }
    }
}
