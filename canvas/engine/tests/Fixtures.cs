// Apps de test (fixtures/apps) :
// - Runtime et Donnees : écrites pour le runtime dans pp-toolkit (contrôles, composants, timers, fonctions canvas ; tables
//   Dataverse avec données de test) ;
// - TestStudio et Dataverse : copies d'apps de pp-toolkit, avec app.msapr (tests Test Studio, tables Dataverse et choix).
// - Connecteurs : connecteur Office 365 Users (WADL du .msapr), réponses simulées (tests/connectors) ;
// - ConnecteurPerso : connecteur personnalisé (jsonplaceholder, corps de requête aplati en arguments), réponses simulées ;
// - SharePoint : liste SharePoint (schéma et capacités du .msapr), données de test.
// Bibliothèques de composants : fixtures/libraries (LibTest, lue par Runtime).
using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

static class Fixtures
{
    public static string Dir(string app) => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", app);

    public static CanvasApp Load(string app) => AppLoader.Load(Dir(app));

    public static Element Element(this CanvasApp app, string name) => app.Elements.Single(e => e.Name == name);
}
