// Ouverture d'une app depuis la page (Hosting/AppRegistry, Hosting/Folders) : un id opaque par chemin, une app chargée
// une fois, rechargée sous le même id, et l'explorateur de dossiers qui marque les apps.
using PpCanvas;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class AppRegistryTests
{
    static AppRegistry Registry() => new(new AppOptions(), (id, name) => DevServer.MediaUrl(5180, id, name), (id, link) => DevServer.ImageUrl(5180, id, link), (id, n) => DevServer.BlobUrl(5180, id, n));

    // Ouvrir un chemin charge l'app et donne l'id qui la sert : /ws/<id>, /media/<id>/<nom>
    [Fact]
    public async Task OpensByPath()
    {
        var registry = Registry();
        var entry = await registry.OpenAsync(Fixtures.Dir("Runtime"));
        Assert.Equal(16, entry.Id.Length);
        Assert.Equal(Path.GetFullPath(Fixtures.Dir("Runtime")), entry.Path);
        Assert.Equal("PP Runtime - Canvas", entry.Name);
        Assert.Contains(entry.App.Elements, e => e.Name == "lblTitre");
        // L'URL des médias porte l'id : deux apps ouvertes ne se partagent pas GET /media
        Assert.Equal($"http://localhost:5180/media/{entry.Id}/logo", entry.Context.MediaUrl!("logo"));
        Assert.Same(entry.App, registry.Find(entry.Id)!.App);
    }

    // Le même chemin ouvert deux fois ne recharge pas : même id, même app
    [Fact]
    public async Task SamePathOpensOnce()
    {
        var registry = Registry();
        var first = await registry.OpenAsync(Fixtures.Dir("Runtime"));
        var second = await registry.OpenAsync(Path.GetFullPath(Fixtures.Dir("Runtime")));
        Assert.Equal(first.Id, second.Id);
        Assert.Same(first.App, second.App);
        Assert.Single(registry.Entries);
    }

    // Recharger relit le disque sous le même id : les URL déjà données (médias, WebSocket) restent valables
    [Fact]
    public async Task ReloadKeepsId()
    {
        var registry = Registry();
        var entry = await registry.OpenAsync(Fixtures.Dir("Runtime"));
        var reloaded = await registry.ReloadAsync(entry.Id);
        Assert.Equal(entry.Id, reloaded!.Id);
        Assert.NotSame(entry.App, reloaded.App);
        Assert.Null(await registry.ReloadAsync("inconnu"));
    }

    // Ce qui n'est pas une app : le message du moteur, tel que la page l'affichera
    [Fact]
    public async Task NotAnAppThrows()
    {
        var registry = Registry();
        var e = await Assert.ThrowsAsync<DirectoryNotFoundException>(() => registry.OpenAsync(Path.Combine(Fixtures.Dir("Runtime"), "Src")));
        Assert.Contains("dossier Src absent", e.Message);
        Assert.Empty(registry.Entries);
    }

    // Fermer retire l'app ; /ws sans id ne répond que tant qu'il n'y en a qu'une
    [Fact]
    public async Task CloseAndSole()
    {
        var registry = Registry();
        var runtime = await registry.OpenAsync(Fixtures.Dir("Runtime"));
        Assert.Equal(runtime.Id, registry.Sole!.Id);
        await registry.OpenAsync(Fixtures.Dir("Reactive"));
        Assert.Null(registry.Sole);
        Assert.True(registry.Close(runtime.Id));
        Assert.Null(registry.Find(runtime.Id));
        Assert.False(registry.Close(runtime.Id));
        // Le chemin libéré peut être ouvert à nouveau, sous un autre id
        Assert.NotEqual(runtime.Id, (await registry.OpenAsync(Fixtures.Dir("Runtime"))).Id);
    }
}

public class FoldersTests
{
    static string Root => Path.Combine(AppContext.BaseDirectory, "fixtures");

    // L'explorateur marque les apps : le dossier des fixtures n'en est pas une, ses apps en sont
    [Fact]
    public void ListsFoldersAndFlagsApps()
    {
        var listing = Folders.Read(Root);
        Assert.Equal(Path.GetFullPath(Root), listing.Path);
        Assert.Equal(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), listing.Parent);
        Assert.Contains(listing.Folders, f => f.Name == "apps" && !f.App);
        Assert.False(Folders.IsApp(Root));

        var apps = Path.Combine(Root, "apps");
        var children = Folders.Read(apps).Folders;
        Assert.Contains(children, f => f.Name == "Runtime" && f.App);
        Assert.DoesNotContain(children, f => f.Name == "libraries");
        // Un dossier d'une app n'est pas une app (pas de Src dessous), ni une bibliothèque de composants
        Assert.False(Folders.IsApp(Path.Combine(Fixtures.Dir("Runtime"), "tests")));
        Assert.False(Folders.IsApp(Path.Combine(Root, "libraries", "pptst_libtest")));
        // Les apps passent avant les autres dossiers, les deux listes triées
        Assert.Equal(children, [.. children.OrderByDescending(f => f.App).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)]);
    }

    // Les fichiers .msapp sont des entrées ouvrables : app et package vrais, aux côtés des dossiers dépaquetés ;
    // un package n'est pas un dossier, on n'y descend pas
    [Fact]
    public void ListsMsappFiles()
    {
        // Packaged : un dossier dont l'unique contenu est un .msapp — le dossier s'ouvre (app, pas package),
        // le fichier aussi (app et package)
        var children = Folders.Read(Path.Combine(Root, "apps", "Packaged")).Folders;
        Assert.Contains(children, f => f.Name == "Runtime.msapp" && f.App && f.Package);
        Assert.True(Folders.IsApp(Path.Combine(Root, "apps", "Packaged")));
        // un .msapp n'est jamais un dossier : pas de descente possible
        Assert.DoesNotContain(children, f => f.Name == "Runtime" && f.Package);
    }

    // Dossier d'export (manifest.json + .msapp unique) marqué app ; zip d'export marqué app+package ; un zip sans
    // .msapp dedans n'est pas listé — sinon tout le contenu des téléchargements monterait dans le panneau
    [Fact]
    public void FlagsExportFoldersAndExportZips()
    {
        var children = Folders.Read(Path.Combine(Root, "apps")).Folders;
        Assert.Contains(children, f => f.Name == "Exportee" && f.App && !f.Package);
        Assert.Contains(children, f => f.Name == "Exportee.zip" && f.App && f.Package);
    }

    // Sans chemin : les racines (les lecteurs sur Windows) ; chemin inconnu : le message qui ira à la page
    [Fact]
    public void RootsAndUnknown()
    {
        var roots = Folders.Read(null);
        Assert.Null(roots.Path);
        Assert.Null(roots.Parent);
        Assert.NotEmpty(roots.Folders);
        var e = Assert.Throws<DirectoryNotFoundException>(() => Folders.Read(Path.Combine(Path.GetTempPath(), "pp-canvas-runtime-absent")));
        Assert.Contains("dossier introuvable", e.Message);
    }

    // Une racine n'a pas de parent : l'accueil remonte alors aux racines
    [Fact]
    public void RootHasNoParent() => Assert.Null(Folders.Read(OperatingSystem.IsWindows() ? @"C:\" : "/").Parent);
}
