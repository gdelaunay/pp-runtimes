// Ligne de commande (Program) : codes de sortie — 0 réussi, 1 un cas échoue, 2 erreur d'utilisation ou de chargement
namespace PpCanvas.Tests;

public class CliTests
{
    static readonly string Apps = Path.Combine(AppContext.BaseDirectory, "fixtures", "apps");

    static int Run(params string[] args) => (int)typeof(PpCanvas.Apps).Assembly.EntryPoint!.Invoke(null, [args])!;

    [Theory]
    [InlineData("inconnue")]
    [InlineData("test")]
    [InlineData("test", "a", "b")]
    [InlineData("test", "a", "--inconnue", "x")]
    [InlineData("test", "a", "--junit")]
    [InlineData("test", "a", "--env", "https://a", "--dataverse", "https://b")]
    [InlineData("test", "a", "--port", "5180")]
    [InlineData("test", "dossier-absent")]
    [InlineData("dev", "--port", "abc")]
    [InlineData("dev", "--front-port", "abc")]
    // Sans argument, la CLI démarre dev (serveur) : ce n'est pas un cas de sortie, il n'est pas ici.
    public void UsageOrLoadError(params string[] args) => Assert.Equal(2, Run(args));

    [Fact]
    public void Version() => Assert.Equal(0, Run("--version"));

    [Fact]
    public void AppWithoutTests() => Assert.Equal(0, Run("test", Path.Combine(Apps, "Carre")));

    [Fact]
    public void JUnit()
    {
        var report = Path.Combine(Path.GetTempPath(), $"pp-canvas-runtime-cli-{Guid.NewGuid():N}.xml");
        try
        {
            Assert.Equal(0, Run("test", Path.Combine(Apps, "Carre"), "--junit", report));
            Assert.True(File.Exists(report));
        }
        finally { File.Delete(report); }
    }
}
