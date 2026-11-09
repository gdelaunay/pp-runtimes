using System.IO.Compression;
using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

// Le .msapp se lit tel quel : mêmes entrées que le .msapr, sans le préfixe msapp/, Src/*.pa.yaml compris.
// Fixtures : Runtime.msapp (archive du dossier Runtime), Exportee (dossier d'export classique : manifest.json +
// un seul .msapp sous Microsoft.PowerApps/apps/<id>/). Une app en archive ne porte ni tests/ ni libraries/.
public class MsappTests
{
    static string Msapp => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Runtime.msapp");

    [Fact]
    public void LoadsArchiveDirectly()
    {
        var app = AppLoader.Load(Msapp);
        Assert.Equal("PP Runtime - Canvas", app.Layout.Name);
        Assert.False(app.Layout.Responsive);
        Assert.Equal(640d, app.Layout.Width);
        Assert.Contains("Accueil", app.Screens);
        // les deux images locales sont dans l'archive (SampleImage, elle, n'a pas d'octets)
        Assert.Equal(2, app.Media.Count(m => m.Content != null));
    }

    // Dossier d'export classique : pas de Src, le .msapp unique est trouvé dessous
    [Fact]
    public void LoadsExportedFolder()
    {
        var app = AppLoader.Load(Fixtures.Dir("Exportee"));
        Assert.Equal("PP Runtime - Canvas", app.Layout.Name);
        Assert.Contains("Accueil", app.Screens);
    }

    // Le chemin passe par Apps.LoadAsync comme la CLI : le contexte d'exécution vient des tests… absents de
    // l'archive — RunContext vide, documenté à la fiche
    [Fact]
    public async Task LoadsThroughAppsWithoutTests()
    {
        var loaded = await Apps.LoadAsync(Msapp, new AppOptions());
        Assert.Equal("PP Runtime - Canvas", loaded.App.Layout.Name);
        Assert.Empty(loaded.Tests.Suites);
    }

    [Fact]
    public void ArchiveWithoutSrcIsRefused()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pp-canvas-sans-src-{Guid.NewGuid():N}.msapp");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            zip.CreateEntry("Properties.json").Open().Close();
        try
        {
            var e = Assert.Throws<InvalidDataException>(() => AppLoader.Load(path));
            Assert.Contains("Src", e.Message);
        }
        finally { File.Delete(path); }
    }

    // YAML invalide dans l'archive : le message porte l'archive et l'entrée
    [Fact]
    public void InvalidYamlNamesTheArchive()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pp-canvas-mauvais-{Guid.NewGuid():N}.msapp");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            using var entry = zip.CreateEntry("Src/Casse.pa.yaml").Open();
            using var writer = new StreamWriter(entry);
            writer.Write("a: [b\n");
        }
        try
        {
            var e = Assert.Throws<InvalidDataException>(() => AppLoader.Load(path));
            Assert.Contains(Path.GetFileName(path), e.Message);
            Assert.Contains("Src/Casse.pa.yaml", e.Message);
        }
        finally { File.Delete(path); }
    }
}
