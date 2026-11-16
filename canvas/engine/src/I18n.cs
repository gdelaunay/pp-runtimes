// Messages en français (langue de référence, écrits dans le code) ou en anglais (en.json, embarqué).
// Langue : CultureInfo.CurrentUICulture, français si c'est du français, anglais sinon. Au démarrage : PP_LANG (fr ou en),
// sinon celle du système (UseTerminalLanguage) ; dans le runtime de dev, celle du navigateur pour chaque requête et chaque
// session (Accept-Language, Hosting/DevServer).
// T($"texte {a}") : la clé est le texte français, valeurs remplacées par {0}, {1}… ; texte absent du catalogue : français.
// Toujours avec $, même sans valeur : T n'accepte qu'une chaîne interpolée (FormattableString).
global using static PpCanvas.I18n;
using System.Globalization;
using System.Text.Json;

namespace PpCanvas;

static class I18n
{
    static readonly CultureInfo French = new("fr-FR"), English = new("en-US");

    // Langue du terminal (sortie de la CLI, journal du runtime de dev), fixée au démarrage ; hors CLI (tests), celle des fils
    static CultureInfo? _terminal;
    public static CultureInfo Terminal => _terminal ?? CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.InstalledUICulture;

    public static void UseTerminalLanguage()
    {
        if (Environment.GetEnvironmentVariable("PP_LANG") is { Length: > 0 } lang)
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = Of(lang);
        _terminal = CultureInfo.CurrentUICulture;
    }

    // fr, fr-CA… → français ; toute autre langue → anglais
    public static CultureInfo Of(string lang) => lang.StartsWith("fr", StringComparison.OrdinalIgnoreCase) ? French : English;

    // Culture des messages de Power Fx (diagnostics et erreurs d'exécution), dans la langue courante
    public static CultureInfo ErrorCulture => IsFrench(CultureInfo.CurrentUICulture) ? French : English;

    static bool IsFrench(CultureInfo culture) => culture.TwoLetterISOLanguageName == "fr";

    static readonly Lazy<Dictionary<string, string>> Catalog = new(() =>
    {
        using var stream = typeof(I18n).Assembly.GetManifestResourceStream("i18n/en.json")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
    });

    public static string T(FormattableString text) => T(text, CultureInfo.CurrentUICulture);

    public static string T(FormattableString text, CultureInfo culture) =>
        !IsFrench(culture) && Catalog.Value.TryGetValue(text.Format, out var en) && en.Length > 0
            ? string.Format(CultureInfo.InvariantCulture, en, text.GetArguments())
            : text.ToString(CultureInfo.InvariantCulture);
}
