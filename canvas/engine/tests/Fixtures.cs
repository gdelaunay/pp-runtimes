// Apps de test (fixtures/apps) :
// - Runtime : écrite pour le runtime (saisie, collections, navigation, contexte, formules nommées, galerie, formulaire, listes) ;
// - TestStudio et Dataverse : copies d'apps de pp-toolkit, avec app.msapr (tests Test Studio, tables Dataverse et choix).
using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

static class Fixtures
{
    public static string Dir(string app) => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", app);

    public static CanvasApp Load(string app) => AppLoader.Load(Dir(app));

    public static Element Element(this CanvasApp app, string name) => app.Elements.Single(e => e.Name == name);
}
