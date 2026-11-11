// Ce que le runtime de dev dit du front embarqué (Hosting/DevServer.FrontendNote) : muet quand le front vient de la
// passe en cours, explicite quand il a été sauté ou non reconstruit — sans ça, le seul symptôme est une UI figée.
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class FrontendNoteTests
{
    [Theory]
    // Le front est de cette passe, ou inchangé depuis la dernière : rien à redire
    [InlineData("""{"status":"built","distUpdated":"2026-11-10T12:00:00Z"}""")]
    [InlineData("""{"status":"up-to-date","distUpdated":"2026-11-10T12:00:00Z"}""")]
    [InlineData("")]              // moteur construit avant cette trace : rien d'affirmé
    [InlineData(null)]
    [InlineData("""pas du json""")] // une meta illisible n'invente pas un défaut
    public static void Quiet(string? meta) => Assert.Null(DevServer.FrontendNote(meta));

    [Fact]
    public static void SkippedSaysHowToUndo()
    {
        var note = DevServer.FrontendNote("""{"status":"skipped"}""");
        Assert.Contains("SkipFrontendBuild", note);
        Assert.Contains("plus ancienne", note);
    }

    [Fact]
    public static void NoNodeGivesTheCommand()
    {
        var note = DevServer.FrontendNote("""{"status":"no-node"}""");
        Assert.Contains("Node.js absent", note);
        Assert.Contains("npm install && npm run build", note);
        // aucun front embarqué du tout : c'est « HasFront » qui le dit, pas la meta — rien d'inventé ici
        Assert.DoesNotContain("date", note);
    }
}
