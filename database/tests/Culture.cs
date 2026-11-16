// Messages de Dataworld en français (langue de référence) quelle que soit la langue de la machine : les tests vérifient leurs textes
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Dataworld.Tests;

static class Culture
{
    [ModuleInitializer]
    internal static void French() => CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = new("fr-FR");
}
