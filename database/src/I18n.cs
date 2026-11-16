// Messages de la CLI et du chargement (schéma, données initiales) en français (langue de référence, écrits dans le code) ou
// en anglais (en.json, embarqué). Langue : PP_LANG (fr ou en), sinon celle du système ; anglais si ce n'est pas le français.
// Les erreurs de la Web API restent en anglais, comme celles de Dataverse.
// T($"texte {a}") : la clé est le texte français, valeurs remplacées par {0}, {1}… ; texte absent du catalogue : français.
global using static Dataworld.I18n;
using System.Globalization;
using System.Text.Json;

namespace Dataworld;

static class I18n
{
    public static void UseTerminalLanguage()
    {
        if (Environment.GetEnvironmentVariable("PP_LANG") is { Length: > 0 } lang)
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture =
                new(lang.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ? "fr-FR" : "en-US");
    }

    static readonly Lazy<Dictionary<string, string>> Catalog = new(() =>
    {
        using var stream = typeof(I18n).Assembly.GetManifestResourceStream("i18n/en.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
    });

    public static string T(FormattableString text) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "fr" && Catalog.Value.TryGetValue(text.Format, out var en) && en.Length > 0
            ? string.Format(CultureInfo.InvariantCulture, en, text.GetArguments())
            : text.ToString(CultureInfo.InvariantCulture);
}
