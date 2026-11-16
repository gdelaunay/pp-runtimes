// Composants locaux. Une formule de la définition (sortie, corps d'OutputFunction ou d'Action, contrôles internes) s'évalue
// pour une instance : la définition (cmpX.Prop) y désigne l'instance en cours. Entrée : formule de l'instance, sinon Default
// de la définition. InputFunction et Event : corps sur l'instance. Saisies des contrôles internes : par instance.
// Composants de bibliothèque : leurs définitions sont chargées avec celles de l'app (Loading/AppLoader), exécutées ici comme
// des composants locaux ; bibliothèque introuvable : instance opaque.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    Stack<Element> _instances = new();

    Element? Definition(Element e) =>
        e.Component is { } name && _elements.TryGetValue(name, out var def) && def.Kind == ElementKind.Component ? def : null;

    // Élément d'une définition de composant (la définition, ses contrôles) : l'écran d'un tel élément est la définition
    bool InDefinition(Element e) => e.Screen != null && _elements.TryGetValue(e.Screen, out var s) && s.Kind == ElementKind.Component;

    Element? CurrentInstance(Element e) =>
        InDefinition(e) && _instances.Count > 0 && _instances.Peek().Component == e.Screen ? _instances.Peek() : null;

    async Task<T> InInstanceAsync<T>(Element instance, Func<Task<T>> action)
    {
        _instances.Push(instance);
        try { return await action(); }
        finally { _instances.Pop(); }
    }

    // Propriété d'une définition lue dans une instance (cmpX.Prop), ou propriété d'une instance sans formule propre : celle de
    // la définition, évaluée pour l'instance. Null : pas une propriété de composant
    async Task<FormulaValue?> ComponentPropertyAsync(Element e, string property, FormulaType type)
    {
        if (e.Kind == ElementKind.Component && CurrentInstance(e) is { } current) return await PropertyAsync(current, property, type);
        if (Definition(e) is not { } def || Formula(e, property) != null || Formula(def, property) is not { } text) return null;
        return Coerce(await InInstanceAsync(e, () => EvalAsync(def, text, false, type)), type);
    }

    // Comp.Fn(args) : corps dans la définition (OutputFunction, Action) ou sur l'instance (InputFunction, Event), paramètres en portée
    async Task<FormulaValue> CallComponentAsync(string target, string function, IReadOnlyList<FormulaValue> args, FormulaType returnType)
    {
        if (!_elements.TryGetValue(target, out var e)) return Error(T($"{target}.{function} : composant inconnu"), returnType);
        var instance = e.Kind == ElementKind.Component ? CurrentInstance(e) : e;
        if (instance == null || Definition(instance) is not { } def || def.Functions.GetValueOrDefault(function) is not { } fn)
            return Error(T($"{target}.{function} : appel hors d'une instance du composant"), returnType);

        var body = Body(def, function) is { } own ? (Owner: def, Text: own)
            : Body(instance, function) is { } onInstance ? (Owner: instance, Text: onInstance)
            : instance.Defaults.GetValueOrDefault(function) is { } fallback ? (Owner: instance, Text: fallback)
            : default;
        if (body.Text == null) return fn.Behavior ? FormulaValue.New(true) : FormulaValue.NewBlank(returnType);
        var locals = FormulaValue.NewRecordFromFields(fn.Params.Select((p, i) => new NamedValue(p.Name, i < args.Count ? args[i] : FormulaValue.NewBlank())));
        // Corps de l'instance : formule de l'app, hors de la portée du composant
        var result = body.Owner == def
            ? await InInstanceAsync(instance, () => EvalAsync(def, body.Text, fn.Behavior, null, locals))
            : await EvalAsync(instance, body.Text, fn.Behavior, null, locals);
        return Coerce(result, returnType);
    }

    static string? Body(Element e, string property) => e.Formulas.GetValueOrDefault(property)?.Text;

    // Reset(instance) : saisies de ses contrôles internes effacées, puis OnReset de la définition
    async Task<FormulaValue> ResetComponentAsync(Element instance)
    {
        RemoveInputs(k => k.StartsWith(instance.Name + "/", StringComparison.Ordinal));
        return Definition(instance) is { } def && Body(def, "OnReset") is { } onReset
            ? await InInstanceAsync(instance, () => EvalAsync(def, onReset, true, null))
            : FormulaValue.New(true);
    }
}
