using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

public class LoaderTests
{
    [Fact]
    public void Elements()
    {
        var app = Fixtures.Load("Runtime");
        Assert.Equal(["Accueil", "Detail", "Liste"], app.Screens);

        var txt = app.Element("txtNom");
        Assert.Equal((ElementKind.Control, "Classic/TextInput", "Accueil", "Accueil"), (txt.Kind, txt.Control, txt.Parent, txt.Screen));
        Assert.Equal(new Formula("\"Nouvelle\"", false), txt.Formulas["Default"]);
        Assert.Equal("Text", txt.Props["Text"]);
        // Défauts du catalogue : propriétés sans formule seulement
        Assert.False(txt.Defaults.ContainsKey("Default"));
        Assert.True(txt.Defaults.ContainsKey("Fill"));

        Assert.True(app.Element("btnAjouter").Formulas["OnSelect"].Behavior);
        Assert.Equal("App", app.Element("App").Symbol);
    }

    [Fact]
    public void GalleriesAndForms()
    {
        var app = Fixtures.Load("Runtime");
        // Galerie : ThisItem pour ses descendants et ses propres formules, sauf Items
        Assert.Equal(("galTaches", "Items"), (app.Element("galTaches").ItemScope, app.Element("galTaches").Items));
        Assert.Equal("galTaches", app.Element("lblNom").ItemScope);
        // Formulaire : ThisItem pour ses cartes ; Mode typé par l'enum FormMode (absent du catalogue)
        var form = app.Element("frmTache");
        Assert.Equal(("DataSource", "Enum:FormMode"), (form.Items, form.Props["Mode"]));
        Assert.Equal("frmTache", app.Element("txtCarteNom").ItemScope);
    }

    [Fact]
    public void DataverseSources()
    {
        var app = Fixtures.Load("Dataverse");
        var essais = app.Data.Sources.Single(s => s.Name == "Essais pp");
        Assert.NotNull(essais.LogicalName);
        var etat = essais.Columns!.Single(c => c.Display == "État");
        Assert.Equal(("Choice", "État (Essais pp)"), (etat.Type, etat.OptionSet));
        Assert.Contains("Ouvert", app.Data.OptionSets["État (Essais pp)"]);
        // Thème moderne et composant de bibliothèque : connus, non typés
        Assert.Null(app.Data.Sources.Single(s => s.Name == "PowerAppsTheme").Columns);
        Assert.Null(app.Element("badge1").Control);
    }

    [Fact]
    public void InvalidYamlIsReported()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "Src"));
            File.WriteAllText(Path.Combine(dir, "Src", "Ecran.pa.yaml"), "Screens:\n  Ecran:\n    Children: [\n");
            var e = Assert.Throws<InvalidDataException>(() => AppLoader.Load(dir));
            Assert.Contains("Ecran.pa.yaml", e.Message);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void MissingSrcIsReported() =>
        Assert.Throws<DirectoryNotFoundException>(() => AppLoader.Load(Fixtures.Dir("Runtime/tests")));
}
