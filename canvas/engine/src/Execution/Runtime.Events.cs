// Événements de l'UI, chacun une action (un lot publié à la fin). Cible : contrôle ou propriété, avec l'instance de composant et
// les identités des lignes des galeries qui l'englobent, de l'externe à l'interne (cmpA/txtNom.Text#@3, btnOk#@3) ; galerie
// seule : sa ligne (galItems#@3). Renvoient l'erreur, null si tout va bien
using System.Globalization;
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    // Action de l'UI en cours : une seule fin d'action, après elle
    bool _acting;

    // Saisie seule, sans OnChange (frappe dans un champ)
    public Task<string?> InputAsync(string target, FormulaValue value) => ActAsync(target, true, async (e, property) =>
    {
        if (!_types.Globals.TryLookupSlot(e.Symbol, out var slot) || _types.Globals.GetTypeFromSlot(slot) is not RecordType type
            || !type.FieldNames.Contains(property)) return Error($"{target} : propriété inconnue", null);
        var key = await KeyAsync(e, property);
        _overrides[key] = Coerce(FromInput(value, type.GetFieldType(property)), type.GetFieldType(property));
        InputChanged(key);
        return FormulaValue.New(true);
    });

    // Saisie validée : OnChange (OnCheck / OnUncheck pour une sortie booléenne)
    public Task<string?> ChangeAsync(string target) => ActAsync(target, false, async (e, _) =>
    {
        var value = e.Control != null && Inputs.TryGetValue(e.Control, out var io) && _types.Globals.TryLookupSlot(e.Symbol, out var slot)
            && _types.Globals.GetTypeFromSlot(slot) is RecordType type && type.FieldNames.Contains(io.Output)
            ? await PropertyAsync(e, io.Output, type.GetFieldType(io.Output)) : FormulaValue.NewBlank();
        return await ChangeAsync(e, value);
    });

    // Clic : OnSelect du contrôle, qui sélectionne sa ligne ; galerie : sélectionne la ligne, puis son OnSelect
    public Task<string?> SelectAsync(string target) => ActAsync(target, false, (e, _) => SelectAsync(e, null, null));

    async Task<string?> ActAsync(string target, bool withProperty, Func<Element, string, Task<FormulaValue>> action)
    {
        if (Target(target, withProperty) is not { } t) return $"{target} : cible inconnue";
        FormulaValue result = FormulaValue.New(true);
        bool found;
        _acting = true;
        try { found = await InRowsAsync(t.Rows, t.Instances, async () => result = await action(t.Element, t.Property)); }
        finally { _acting = false; }
        await SettleAsync();
        return !found ? $"{target} : ligne introuvable" : result is ErrorValue error ? Errors(error) : null;
    }

    // Date saisie en texte ISO (l'UI n'envoie que du texte, des nombres et des booléens)
    static FormulaValue FromInput(FormulaValue value, FormulaType type) =>
        value is StringValue s && DateTime.TryParse(s.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            ? type == FormulaType.Date ? FormulaValue.NewDateOnly(date.Date) : type == FormulaType.DateTime ? FormulaValue.New(date) : value
            : value;

    // Élément, propriété, instance et lignes d'une cible ; null si elle ne désigne rien
    (Element Element, string Property, (Element, string)[] Rows, Element[] Instances)? Target(string target, bool withProperty)
    {
        var hash = target.IndexOf('#');
        var head = hash < 0 ? target : target[..hash];
        string[] ids = hash < 0 ? [] : target[(hash + 1)..].Split('#');
        Element? instance = null;
        if (head.IndexOf('/') is var slash and >= 0)
        {
            if (!_elements.TryGetValue(head[..slash], out instance)) return null;
            head = head[(slash + 1)..];
        }
        var dot = head.IndexOf('.');
        if (withProperty != dot >= 0) return null;
        var (name, property) = dot < 0 ? (head, "") : (head[..dot], head[(dot + 1)..]);
        if (!_elements.TryGetValue(name, out var e) || InDefinition(e) != (instance != null)
            || instance != null && Definition(instance)?.Name != e.Screen) return null;
        // Galeries englobantes : propriété, ou contrôle (galerie : la sienne d'abord), de l'interne à l'externe
        var galleries = (withProperty || !IsGallery(e) ? Enclosing(e, property) : Outers(e)).Reverse().ToList();
        if (galleries.Count != ids.Length) return null;
        return (e, property, [.. galleries.Zip(ids)], instance == null ? [] : [instance]);
    }

    IEnumerable<Element> Outers(Element g)
    {
        for (Element? x = g; x != null; x = OuterGallery(x)) yield return x;
    }
}
