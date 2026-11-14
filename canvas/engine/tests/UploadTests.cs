// Dépôt d'un .msapp depuis la page (Hosting/Upload) : le cache keyed par empreinte retrouve la même app pour les
// mêmes octets, et un redépôt sous un autre nom se distingue ; la suite est la voie ordinaire du registre.
using PpCanvas;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class UploadTests
{
    static byte[] MsappBytes() => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Packaged", "Runtime.msapp"));

    [Fact]
    public async Task SameBytesOpenTheSameApp()
    {
        var registry = new AppRegistry(new AppOptions(), (id, name) => DevServer.MediaUrl(5180, id, name), (id, link) => DevServer.ImageUrl(5180, id, link), (id, n) => DevServer.BlobUrl(5180, id, n));
        var bytes = MsappBytes();
        var staged = Upload.Stage(bytes, "Runtime.msapp");
        Assert.Equal(staged, Upload.Stage(bytes, "Runtime.msapp")); // contenu immuable : même empreinte, même chemin
        var entry = await registry.OpenAsync(staged);
        Assert.Equal("PP Runtime - Canvas", entry.Name);
        Assert.Same(entry.App, (await registry.OpenAsync(Upload.Stage(MsappBytes(), "Runtime.msapp"))).App);

        // un autre nom, mêmes octets : autre chemin, donc autre ouverture (la page ne ment pas sur l'origine)
        Assert.NotEqual(staged, Upload.Stage(bytes, "Renommee.msapp"));
    }

    [Fact]
    public void RefusesGarbage()
    {
        Assert.Throws<InvalidDataException>(() => Upload.Stage([], "Vide.msapp"));
        // le nom traverse Path.GetFileName : ce qui ressemble à une traversée n'est que le dernier segment
        Assert.Equal("evil.msapp", Path.GetFileName(Upload.Stage(MsappBytes(), @"..\..\evil.msapp")));
    }
}
