// Catalogue des contrôles (reference/, extrait de la doc Microsoft par pp-toolkit, embarqué dans l'assembly) :
// propriétés typées et défauts
using System.Text.Json;
using PpCanvas.Model;

namespace PpCanvas.Loading;

// Type : nom du catalogue (Text, Number, Enum, Behavior…), absent si non documenté. Default : formule par défaut.
// Params : paramètres d'une propriété fonction de composant
sealed record PropertyDef(string? Type, string? Default = null, string? Enum = null, List<string>? Values = null, IReadOnlyList<Parameter>? Params = null)
{
    // Type du modèle : nom du catalogue, Enum:<nom> pour un enum
    public string ModelType => Type == "Enum" && Enum != null ? $"Enum:{Enum}" : Type ?? "Untyped";
}

sealed record Nesting(bool Replicates);

sealed record ControlDef(
    string Name,
    Nesting? Nesting,
    Dictionary<string, PropertyDef>? Inputs,
    Dictionary<string, PropertyDef>? Outputs,
    Dictionary<string, Dictionary<string, PropertyDef>>? VariantInputs,
    Dictionary<string, PropertyDef>? AutoLayoutInputs,
    Dictionary<string, PropertyDef>? GridLayoutInputs)
{
    public IEnumerable<Dictionary<string, PropertyDef>> Groups =>
        new[] { Inputs, Outputs, AutoLayoutInputs, GridLayoutInputs }.Concat(VariantInputs?.Values ?? Enumerable.Empty<Dictionary<string, PropertyDef>>()).OfType<Dictionary<string, PropertyDef>>();
}

sealed class Catalog
{
    static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };
    static Catalog? _instance;

    public IReadOnlyDictionary<string, ControlDef> Controls { get; }
    public ControlDef App { get; }
    public ControlDef Screen { get; }

    Catalog()
    {
        Controls = Read<Dictionary<string, ControlDef>>("controls.json").Values.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);
        var appScreen = Read<Dictionary<string, JsonElement>>("app-screen.json");
        App = appScreen["App"].Deserialize<ControlDef>(Options)! with { Name = "App" };
        Screen = appScreen["Screen"].Deserialize<ControlDef>(Options)! with { Name = "Screen" };
    }

    public static Catalog Instance => _instance ??= new Catalog();

    static T Read<T>(string file)
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream($"reference/{file}")
            ?? throw new InvalidOperationException($"reference/{file} absent de l'assembly");
        return JsonSerializer.Deserialize<T>(stream, Options)!;
    }

    // Valeurs de chaque enum du catalogue (contrôles, App, Screen)
    public Dictionary<string, IReadOnlyList<string>> Enums()
    {
        var enums = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var control in Controls.Values.Append(App).Append(Screen))
            foreach (var def in control.Groups.SelectMany(g => g.Values))
            {
                if (def.Type != "Enum" || def.Enum == null || def.Values == null) continue;
                if (!enums.TryGetValue(def.Enum, out var values)) enums[def.Enum] = values = [];
                foreach (var v in def.Values) if (!values.Contains(v)) values.Add(v);
            }
        return enums.ToDictionary(e => e.Key, e => (IReadOnlyList<string>)e.Value, StringComparer.Ordinal);
    }
}
