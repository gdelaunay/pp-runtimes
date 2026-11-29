// Le chemin de la CLI (Apps.LoadAsync) sur un .msapp sans tests/ : RunContext vide. La lecture des archives
// elles-mêmes (.msapp, export, zip) est testée dans la lib Pp.Canvas.
using PpCanvas;

namespace PpCanvas.Tests;

public class MsappTests
{
    static string Msapp => Path.Combine(AppContext.BaseDirectory, "fixtures", "apps", "Packaged", "Runtime.msapp");

    [Fact]
    public async Task LoadsThroughAppsWithoutTests()
    {
        var loaded = await Apps.LoadAsync(Msapp, new AppOptions());
        Assert.Equal("PP Runtime - Canvas", loaded.App.Layout.Name);
        Assert.Empty(loaded.Tests.Suites);
    }
}
