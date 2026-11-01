// Réécritures d'une formule avant son exécution par le moteur standard, pour ce que Studio accepte et pas lui :
// Self et Parent → nom du contrôle ; SetProperty(Ctrl.Prop, v) → SetProperty("Ctrl.Prop", v) (la cible doit rester un
// nom, pas une valeur) ; Filter(T, c1, c2) → Filter(T, (c1) && (c2)) (une seule condition pour le moteur).
using Microsoft.PowerFx;
using Microsoft.PowerFx.Syntax;
using PpCanvas.Model;

namespace PpCanvas.Execution;

static class FormulaRewriter
{
    public static string Rewrite(Engine engine, string text, ParserOptions options, Element? owner)
    {
        var parse = engine.Parse(text, options);
        var visitor = new Collector();
        parse.Root.Accept(visitor);
        var edits = new List<(Span Span, string Text)>();
        foreach (var node in visitor.Self)
            if (owner != null) edits.Add((node.GetCompleteSpan(), owner.Name));
        foreach (var node in visitor.Parent)
            if (owner?.Parent != null) edits.Add((node.GetCompleteSpan(), owner.Parent));
        foreach (var target in visitor.SetPropertyTargets)
            edits.Add((target.GetCompleteSpan(), $"\"{target.Left}.{target.Right.Name.Value}\""));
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

    sealed class Collector : IdentityTexlVisitor
    {
        public readonly List<SelfNode> Self = [];
        public readonly List<ParentNode> Parent = [];
        public readonly List<DottedNameNode> SetPropertyTargets = [];
        public readonly List<TexlNode[]> FilterConditions = [];
        public override void Visit(SelfNode node) => Self.Add(node);
        public override void Visit(ParentNode node) => Parent.Add(node);
        public override bool PreVisit(CallNode node)
        {
            if (node.Head.Name.Value == "SetProperty" && node.Args.ChildNodes is [DottedNameNode { Left: FirstNameNode } target, ..])
                SetPropertyTargets.Add(target);
            if (node.Head.Name.Value == "Filter" && node.Args.ChildNodes.Count > 2)
                FilterConditions.Add([.. node.Args.ChildNodes.Skip(1)]);
            return true;
        }
    }
}
