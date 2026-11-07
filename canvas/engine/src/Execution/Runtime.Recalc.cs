// Réactivité. Chaque propriété lue est une cellule : sa valeur est gardée avec ce qu'elle a lu (autres cellules, variables,
// collections, tables, formules nommées, variables de contexte, état des contrôles : les « atomes »). Une écriture invalide les
// cellules qui dépendent de son atome, de proche en proche ; elles sont recalculées à leur prochaine lecture. Clé d'une cellule :
// celle d'une saisie (KeyAsync : lignes des galeries, instance de composant), son contexte d'évaluation.
// Atomes : v:<nom> (variable, collection, table, formule nommée), c:<écran>.<nom> (variable de contexte), i:<contrôle> (saisies),
// s:<galerie> (sélection), f:<formulaire> (mode, enregistrement), t:<timer> (Value), e:<table> (Errors), screen (écran courant).
// Après chaque action (évaluation de premier niveau, avancée des timers) : OnUpdate reçoit les valeurs changées de l'écran
// courant, si une UI écoute ; Verify compare chaque cellule en cache à son évaluation complète, sans cache (Inconsistencies).
using System.Globalization;
using Microsoft.PowerFx;
using Microsoft.PowerFx.Syntax;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Valeur d'une cellule, et de quoi la recalculer dans son contexte (lignes des galeries, instances de composant) pour Verify
    sealed record Cell(FormulaValue Value, FormulaType? Type, Func<Task<FormulaValue>> Compute, Dictionary<string, int> Rows, Element[] Instances);

    readonly Dictionary<string, Cell> _cells = new(StringComparer.Ordinal);
    // Atome → cellules qui l'ont lu
    readonly Dictionary<string, HashSet<string>> _dependents = new(StringComparer.Ordinal);
    // Lectures de chaque cellule en cours de calcul
    readonly Stack<HashSet<string>> _reads = new();
    // Formules nommées : atome → variable et texte
    readonly Dictionary<string, (ISymbolSlot Slot, string Text, FormulaType Type)> _named = new(StringComparer.Ordinal);
    // Évaluation sans cache (Verify) ; imbrication trop profonde pendant un calcul : rien n'est gardé ; action terminée en cours
    bool _fresh, _overflow, _settling;

    // UI à l'écoute : valeurs changées de l'écran courant après chaque action (nom : clé de la cellule, Label1.Text, lblNom.Text#@2)
    public Action<string, FormulaValue>? OnUpdate { get; set; }
    // Évaluations de formules depuis le début (coût d'une action)
    public int Evaluations { get; private set; }
    // Vérification du cache après chaque action ; écarts relevés (dépendance oubliée), jamais vidés
    public bool Verify { get; set; }
    public List<string> Inconsistencies { get; } = [];

    void ResetCells()
    {
        _cells.Clear();
        _dependents.Clear();
        _published.Clear();
        _publishedScreen = null;
    }

    void Track(string atom)
    {
        if (!_fresh && _reads.Count > 0) _reads.Peek().Add(atom);
    }

    // Cellules qui dépendent de l'atome, de proche en proche
    void Invalidate(string atom)
    {
        var pending = new Stack<string>([atom]);
        while (pending.TryPop(out var next))
            if (_dependents.Remove(next, out var keys))
                foreach (var key in keys)
                    if (_cells.Remove(key)) pending.Push(key);
    }

    // Valeur de la cellule : en cache, sinon calculée dans son contexte (rows : lignes des galeries qui l'englobent) et gardée
    // avec ses lectures. Déjà en cache sous un autre type : calculée sans être gardée, ses lectures vont à la cellule qui la lit
    async Task<FormulaValue> CellAsync(string key, FormulaType? type, Dictionary<string, int> rows, Func<Task<FormulaValue>> compute)
    {
        Cell? cell = null;
        var known = !_fresh && _cells.TryGetValue(key, out cell);
        if (known && Equals(cell!.Type, type))
        {
            Track(key);
            return cell.Value;
        }
        var instances = _instances.ToArray();
        if (_fresh || known) return await InContextAsync(rows, instances, compute);

        Track(key);
        _reads.Push(new(StringComparer.Ordinal));
        FormulaValue value;
        HashSet<string> reads;
        try { value = await InContextAsync(rows, instances, compute); }
        finally { reads = _reads.Pop(); }
        if (_overflow) return value;
        _cells[key] = new Cell(value, type, compute, rows, instances);
        foreach (var atom in reads)
        {
            if (!_dependents.TryGetValue(atom, out var dependents)) _dependents[atom] = dependents = new(StringComparer.Ordinal);
            dependents.Add(key);
        }
        return value;
    }

    async Task<FormulaValue> InContextAsync(Dictionary<string, int> rows, Element[] instances, Func<Task<FormulaValue>> compute)
    {
        var (savedRows, savedInstances) = (_rows, _instances);
        (_rows, _instances) = (new(rows, StringComparer.Ordinal), new Stack<Element>(instances.Reverse()));
        try { return await compute(); }
        finally { (_rows, _instances) = (savedRows, savedInstances); }
    }

    // Lignes en cours des galeries qui englobent la propriété : seules à compter pour sa valeur (un contrôle d'une autre galerie
    // vaut celui de sa ligne sélectionnée)
    Dictionary<string, int> ScopedRows(Element e, string property)
    {
        var rows = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var g in Enclosing(e, property))
            if (_rows.TryGetValue(g.Name, out var row)) rows[g.Name] = row;
        return rows;
    }

    // Formule d'une propriété évaluée sans conversion (Items, Item, Default…), gardée comme une cellule (clé préfixée de =)
    async Task<FormulaValue?> FormulaCellAsync(Element e, string property, bool rowScope) =>
        Formula(e, property) is { } text
            ? await CellAsync("=" + await KeyAsync(e, property), null, ScopedRows(e, property), () => EvalAsync(e, text, false, null, rowScope: rowScope))
            : null;

    // ---- Formules nommées ----

    void DeclareNamedFormulas()
    {
        foreach (var (name, text) in _types.NamedFormulas)
            if (_types.Globals.TryLookupSlot(name, out var slot)) _named["v:" + name] = (slot, text, _types.Globals.GetTypeFromSlot(slot));
    }

    // Cellule dont la valeur est rangée dans sa variable, que le moteur lit ; en erreur, la variable garde sa valeur
    Task<FormulaValue> NamedFormulaAsync(string atom)
    {
        var (slot, text, type) = _named[atom];
        return CellAsync(atom, null, [], async () =>
        {
            var value = await EvalAsync(null, text, false, type);
            if (value is not ErrorValue) _globalValues.Set(slot, value);
            return value;
        });
    }

    // ---- Défauts constants ----

    // Valeurs des formules constantes (défauts du catalogue : 4, RGBA(0, 0, 0, 0), Align.Left), par type et texte : calculées une
    // fois pour toutes les cellules, sans lecture donc sans invalidation. Valeurs simples seulement (pas de table partagée)
    readonly Dictionary<string, FormulaValue> _constants = new(StringComparer.Ordinal);
    readonly Dictionary<string, bool> _pure = new(StringComparer.Ordinal);

    // Fonctions dont le résultat change d'un appel à l'autre
    static readonly HashSet<string> Volatile = new(["Now", "Today", "UTCNow", "UTCToday", "Rand", "RandBetween", "GUID", "User", "Param"], StringComparer.Ordinal);

    // Formule indépendante de tout état : ni Self, Parent, ThisItem, ni élément, variable ou objet global, ni fonction volatile
    bool IsConstant(string text)
    {
        if (_pure.TryGetValue(text, out var known)) return known;
        var scan = new PurityScan();
        _engine.Parse(text, Options(false)).Root.Accept(scan);
        return _pure[text] = !scan.Impure && scan.Names.All(n => n != "ThisItem" && !_symbols.ContainsKey(n) && !_types.Globals.TryLookupSlot(n, out _));
    }

    async Task<FormulaValue> ConstantAsync(Element e, string text, FormulaType type)
    {
        var key = $"{type._type}\u0001{text}";
        if (!_fresh && _constants.TryGetValue(key, out var known)) return known;
        var value = Coerce(await EvalAsync(e, text, false, type, rowScope: false), type);
        if (!_fresh && value is not (ErrorValue or RecordValue or TableValue)) _constants[key] = value;
        return value;
    }

    sealed class PurityScan : IdentityTexlVisitor
    {
        public bool Impure;
        public readonly HashSet<string> Names = new(StringComparer.Ordinal);
        public override void Visit(SelfNode node) => Impure = true;
        public override void Visit(ParentNode node) => Impure = true;
        public override void Visit(FirstNameNode node) => Names.Add(node.Ident.Name.Value);

        public override bool PreVisit(CallNode node)
        {
            Impure |= Volatile.Contains(node.Head.Name.Value);
            return true;
        }
    }

    // ---- Lectures d'une formule ----

    // Atomes des noms de la formule (variables, collections, tables, formules nommées, variables de contexte de l'écran), corps
    // des fonctions utilisateur appelées compris ; un nom de colonne homonyme compte aussi (lecture en trop, sans effet)
    string[] Reads(TexlNode root, string? screen)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        CollectNames(root, names, new HashSet<string>(StringComparer.Ordinal));
        var context = screen != null ? _types.Contexts.GetValueOrDefault(screen) : null;
        return [.. names.Select(n =>
            context?.TryLookupSlot(n, out _) == true ? $"c:{screen}.{n}"
            : !_symbols.ContainsKey(n) && _types.Globals.TryLookupSlot(n, out _) ? "v:" + n
            : null).OfType<string>()];
    }

    void CollectNames(TexlNode root, HashSet<string> names, HashSet<string> functions)
    {
        var collector = new NameCollector();
        root.Accept(collector);
        names.UnionWith(collector.Names);
        foreach (var call in collector.Calls)
            if (_types.UserFunctions.TryGetValue(call, out var body) && functions.Add(call))
                CollectNames(_engine.Parse(body, Options(true)).Root, names, functions);
    }

    sealed class NameCollector : IdentityTexlVisitor
    {
        public readonly HashSet<string> Names = new(StringComparer.Ordinal);
        public readonly HashSet<string> Calls = new(StringComparer.Ordinal);
        public override void Visit(FirstNameNode node) => Names.Add(node.Ident.Name.Value);

        public override bool PreVisit(CallNode node)
        {
            if (node.Head.Namespace.IsRoot) Calls.Add(node.Head.Name.Value);
            return true;
        }
    }

    // ---- Fin d'une action ----

    async Task SettleAsync()
    {
        if (_settling || _fresh) return;
        _settling = true;
        try
        {
            if (Verify) await VerifyAsync();
            if (OnUpdate != null) await PublishAsync();
        }
        finally { _settling = false; }
    }

    // Chaque cellule en cache comparée à son évaluation complète, sans cache, dans son contexte
    async Task VerifyAsync()
    {
        // Formules nommées à jour : leur variable est lue telle quelle
        foreach (var atom in _named.Keys)
            if (!_cells.ContainsKey(atom)) await NamedFormulaAsync(atom);
        _fresh = true;
        try
        {
            foreach (var (key, cell) in _cells.ToList())
            {
                var (cached, now) = (Canonical(cell.Value), Canonical(await InContextAsync(cell.Rows, cell.Instances, cell.Compute)));
                if (cached != now) Inconsistencies.Add($"{key} : {cached} en cache, {now} recalculé");
            }
        }
        finally { _fresh = false; }
    }

    // ---- UI à l'écoute ----

    // Dernière valeur envoyée par nom : cellule (inchangée tant qu'elle est en cache) et forme textuelle
    readonly Dictionary<string, (Cell? Cell, string Text)> _published = new(StringComparer.Ordinal);
    string? _publishedScreen;

    // Propriétés de l'App et des éléments de l'écran courant ; contrôles de galerie ligne par ligne ; contrôles d'un composant
    // par instance. Nouvel écran : tout est envoyé
    async Task PublishAsync()
    {
        if (CurrentScreen == null) return;
        if (_publishedScreen != CurrentScreen)
        {
            _published.Clear();
            _publishedScreen = CurrentScreen;
        }
        if (_appElement != null) await PublishElementAsync(_appElement, inRows: false);
        await PublishScopeAsync([.. _elements.Values.Where(e => e.Screen == CurrentScreen)], null);
    }

    // Éléments d'une portée : hors galerie (gallery null), ou dans la ligne en cours de la galerie
    async Task<bool> PublishScopeAsync(List<Element> elements, string? gallery)
    {
        foreach (var e in elements.Where(e => Container(e) == gallery))
        {
            await PublishElementAsync(e, inRows: false);
            if (IsGallery(e))
                for (var row = 1; row <= Rows(await ItemsAsync(e)).Count; row++)
                    await InRowAsync(e.Name, row, async () => await PublishElementAsync(e, inRows: true) && await PublishScopeAsync(elements, e.Name));
            if (e.Kind == ElementKind.Control && Definition(e) is { } def)
                await InInstanceAsync(e, () => PublishScopeAsync([.. _elements.Values.Where(c => c.Screen == def.Name && c.Kind == ElementKind.Control)], null));
        }
        return true;
    }

    // Galerie dont les lignes contiennent l'élément
    string? Container(Element e) => (IsGallery(e) ? OuterGallery(e) : GalleryOf(e))?.Name;

    // Propriétés de l'élément ; d'une galerie, celles hors de ses lignes, ou celles propres à chaque ligne (inRows)
    async Task<bool> PublishElementAsync(Element e, bool inRows)
    {
        if (!_types.Globals.TryLookupSlot(e.Symbol, out var slot) || _types.Globals.GetTypeFromSlot(slot) is not RecordType type) return true;
        foreach (var property in e.Props.Keys.Where(type.FieldNames.Contains))
        {
            if (inRows == (!IsGallery(e) || OutsideRows(e, property))) continue;
            var key = await KeyAsync(e, property);
            var value = await PropertyAsync(e, property, type.GetFieldType(property));
            var cell = _cells.GetValueOrDefault(key);
            var known = _published.TryGetValue(key, out var last);
            if (known && cell != null && ReferenceEquals(last.Cell, cell)) continue;
            var text = Canonical(value);
            _published[key] = (cell, text);
            if (!known || last.Text != text) OnUpdate?.Invoke(key, value);
        }
        return true;
    }

    // Forme textuelle d'une valeur, pour comparer : profondeur bornée (lookups et relations se suivent sans fin)
    static string Canonical(FormulaValue value, int depth = 3) => value switch
    {
        BlankValue => "Blank()",
        ErrorValue e => $"Error({Errors(e)})",
        ControlRecord c => c.Element.Name,
        StringValue s => $"\"{s.Value}\"",
        OptionSetValue o => o.Option,
        RecordValue when depth == 0 => "{…}",
        RecordValue r => "{" + string.Join(", ", r.Fields.Select(f => $"{f.Name}: {Canonical(f.Value, depth - 1)}")) + "}",
        TableValue when depth == 0 => "[…]",
        TableValue t => "[" + string.Join(", ", t.Rows.Select(r => r.IsValue ? Canonical(r.Value, depth - 1) : r.IsError ? Canonical(r.Error, depth - 1) : "Blank()")) + "]",
        _ => Convert.ToString(value.ToObject(), CultureInfo.InvariantCulture) ?? "",
    };
}
