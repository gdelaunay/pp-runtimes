using System.IO.Compression;
using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

// Le .msapp se lit tel quel : mêmes entrées que le .msapr, sans le préfixe msapp/, Src/*.pa.yaml compris.
// Fixtures : Runtime.msapp (archive du dossier Runtime), Exportee (dossier d'export classique : manifest.json +
// un seul .msapp sous Microsoft.PowerApps/apps/<id>/). Une app en archive ne porte ni tests/ ni libraries/.
public class MsappTests
{
    static string Msapp => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Packaged", "Runtime.msapp");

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

    // Zip d'export (dossier classique compressé) : le .msapp unique dessous est extrait puis suivi
    [Fact]
    public void LoadsExportZip()
    {
        var app = AppLoader.Load(Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Exportee.zip"));
        Assert.Equal("PP Runtime - Canvas", app.Layout.Name);
        Assert.Contains("Accueil", app.Screens);
    }

    // Un zip sans .msapp se refuse clairement ; deux, on ne devine pas
    [Fact]
    public void ZipsAreRefusedOnTheirContents()
    {
        string Make(params string[] entries)
        {
            var path = Path.Combine(Path.GetTempPath(), $"pp-canvas-zip-{Guid.NewGuid():N}.zip");
            using var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create);
            foreach (var name in entries) zip.CreateEntry($"Microsoft.PowerApps/apps/x/{name}").Open().Close();
            return path;
        }
        var none = Make("manifest.json");
        var two = Make("a.msapp", "b.msapp");
        try
        {
            Assert.Contains("aucun .msapp", Assert.Throws<InvalidDataException>(() => AppLoader.Load(none)).Message);
            Assert.Contains("plusieurs .msapp", Assert.Throws<InvalidDataException>(() => AppLoader.Load(two)).Message);
        }
        finally { File.Delete(none); File.Delete(two); }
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
