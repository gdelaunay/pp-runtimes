// Apps de test (fixtures/apps) :
// - Runtime et Donnees : écrites pour le runtime dans pp-toolkit (contrôles, composants, timers, fonctions canvas ; tables
//   Dataverse avec données de test) ; Runtime porte un .msapr réduit à son layout (Fixe, 640 × 1136) et à ses
//   images (logo et « Mon Logo été », fichiers locaux, banniere PNG 8×4 pour les mesures Image, et SampleImage, SampleCardImage, SampleCardHeaderImage, au format relevé d'un
//   export Studio ; SampleAudio et SampleVideo, au même format supposé, pour les lecteurs de l'écran Detail ; SamplePdf, relevé d'un export, pour la visionneuse de l'écran Documents), aux données d'exemple ModernCardGallerySample (relevées du même export), et un champ à
//   DelayOutput vrai (txtDiffere) ;
// - Reactive : app en layout Réactif (Reactive.msapr : DocumentLayoutScaleToFit à false), ce qui se rend lit App.Width/Height ;
// - Carre : app en Fixe carrée (800 × 800), pour Screen.Orientation et Screen.Size à l'égalité de deux seuils ;
// - Themes : app à thèmes modernes (Themes.msapr : References/ModernThemes.json relevé des exports Studio themes-5 à
//   themes-7), thème actif Orange, pour la rampe de marque calculée, le verrou, les teintes retouchées et ce qu'en
//   publient les défauts du catalogue ;
// - TestStudio et Dataverse : copies d'apps de pp-toolkit, avec app.msapr (tests Test Studio, tables Dataverse et choix).
// - Connecteurs : connecteur Office 365 Users (WADL du .msapr), réponses simulées (tests/connectors) ;
// - ConnecteurPerso : connecteur personnalisé (jsonplaceholder, corps de requête aplati en arguments), réponses simulées ;
// - SharePoint : liste SharePoint (schéma et capacités du .msapr), données de test.
// - Conteneurs : conteneurs auto, grille et manuel aux configurations relevées (positions calculées des enfants).
// - Galeries : galeries de l'écran de relevé Screen10 (relevé Studio « Gallery ») ; libellés à hauteur automatique.
// - Formulaires : formulaire de l'écran de relevé Screen11 (cartes générées, modes, soumission) et sa copie à une colonne
//   (Screen16) ; collection Taches et événements collectés dans colFs.
// - Tables : table de données de l'écran de relevé Screen14 (relevé Studio « DataTable et ModernDataGrid »).
// Bibliothèques de composants : fixtures/libraries (pptst_libtest, lue par Runtime).
using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

static class Fixtures
{
    public static string Dir(string app) => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", app);

    public static CanvasApp Load(string app) => AppLoader.Load(Dir(app));

    public static Element Element(this CanvasApp app, string name) => app.Elements.Single(e => e.Name == name);

    // Démarre puis ouvre l'écran donné : seul l'écran affiché est publié
    public static async Task StartOnAsync(this PpCanvas.Execution.Runtime runtime, string screen)
    {
        Xunit.Assert.Null(await runtime.StartAsync());
        Xunit.Assert.False(await runtime.EvalAsync(null, $"Navigate({screen})", true, null) is Microsoft.PowerFx.Types.ErrorValue);
    }
}
