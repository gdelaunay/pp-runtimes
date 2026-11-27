using PpCanvas.Loading;
using PpCanvas.Model;

namespace PpCanvas.Tests;

public class LoaderTests
{
    // Layout de l'app : les clés DocumentLayout*, ShowStatusBar, Name et DocumentAppType de msapp/Properties.json du .msapr ; une app
    // sans ces clés prend les défauts d'une app neuve (Fixe, téléphone portrait). Le type d'app pose les minima d'écran et les
    // seuils de taille que Studio écrit dans les règles de l'App
    [Fact]
    public void Layout()
    {
        var runtime = Fixtures.Load("Runtime").Layout;
        Assert.False(runtime.Responsive);
        Assert.Equal(640d, runtime.Width);
        Assert.Equal(1136d, runtime.Height);
        Assert.True(runtime.MaintainAspectRatio);
        Assert.False(runtime.ShowStatusBar);
        Assert.Equal("PP Runtime - Canvas", runtime.Name);
        Assert.Equal(640d, runtime.Screens.MinWidth);
        Assert.Equal([1200d, 1800d, 2400d], runtime.Screens.SizeBreakpoints);

        // App de test en paysage, relevée de Studio : tablette ou web → minima 320, seuils [600, 900, 1200]
        var sharepoint = Fixtures.Load("SharePoint").Layout;
        Assert.False(sharepoint.Responsive);
        Assert.Equal(1366d, sharepoint.Width);
        Assert.Equal(768d, sharepoint.Height);
        Assert.Equal(320d, sharepoint.Screens.MinWidth);
        Assert.Equal([600d, 900d, 1200d], sharepoint.Screens.SizeBreakpoints);

        // Fixture Réactive : DocumentLayoutScaleToFit à false, ratio libre, app pour tablette ou web
        var reactive = Fixtures.Load("Reactive").Layout;
        Assert.True(reactive.Responsive);
        Assert.Equal(640d, reactive.Width);
        Assert.Equal(900d, reactive.Height);
        Assert.False(reactive.MaintainAspectRatio);
        Assert.Equal(320d, reactive.Screens.MinHeight);

        // Type web : défauts de la tablette (relevé sur une app passée de DesktopOrTablet à Web) ; type inconnu : téléphone
        var web = ScreenRules.ByAppType("Web");
        Assert.Equal((320d, 320d), (web.MinWidth, web.MinHeight));
        Assert.Equal([600d, 900d, 1200d], web.SizeBreakpoints);
        Assert.Equal(640d, ScreenRules.ByAppType("Autre").MinWidth);
    }

    // Limite de lignes de données : DefaultConnectedDataSourceMaxGetRowsCount de msapp/Properties.json (relevé d'un export) ;
    // clé absente : 500, le défaut de Power Apps
    [Fact]
    public void RowLimit()
    {
        Assert.Equal(500, Fixtures.Load("Carre").Data.RowLimit);
        var path = Path.Combine(Path.GetTempPath(), $"pp-canvas-limite-{Guid.NewGuid():N}.msapr");
        using (var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
        {
            using var writer = new StreamWriter(zip.CreateEntry("msapp/Properties.json").Open());
            writer.Write("""{ "DefaultConnectedDataSourceMaxGetRowsCount": 2000 }""");
        }
        try
        {
            using var msapr = new Msapr(System.IO.Compression.ZipFile.OpenRead(path));
            Assert.Equal(2000, msapr.Data().RowLimit);
        }
        finally { File.Delete(path); }
    }

    // Les minima et seuils du type d'app arrivent dans le modèle comme défauts de l'App, lus par les formules par défaut du
    // catalogue ; une formule que l'app pose sur SizeBreakpoints les remplace à l'évaluation (RecalcTests.LayoutPublished)
    [Fact]
    public void AppDisplayDefaults()
    {
        var app = Fixtures.Load("Dataverse").Element("App");
        Assert.Equal("640", app.Defaults["MinScreenWidth"]);
        Assert.Equal("[1200, 1800, 2400]", app.Defaults["SizeBreakpoints"]);
        Assert.Equal("[600, 900, 1200]", Fixtures.Load("TestStudio").Element("App").Defaults["SizeBreakpoints"]);
        Assert.Equal("[300, 500, 640]", Fixtures.Load("Runtime").Element("App").Formulas["SizeBreakpoints"].Text);
    }

    // Médias de l'app : les images, sons et vidéos de References/Resources.json du .msapr. Fichier local : ses octets, lus à Path (relatif au
    // dossier msapp, Assets\Images\<guid>.png) ; ressource Uri (SampleImage, SampleCardImage) : sans octets, son chemin chez
    // le player. Le nom garde espaces et accents. Un export sans image ajoutée n'a que SampleImage ; une app sans
    // Resources.json n'a aucun média
    [Fact]
    public void Media()
    {
        var media = Fixtures.Load("Runtime").Media;
        Assert.Equal(["SampleImage", "SampleAudio", "SampleVideo", "SampleCardImage", "SampleCardHeaderImage", "logo", "Mon Logo été", "banniere", "SamplePdf"], media.Select(m => m.Name));
        Assert.NotNull(media[6].Content);
        // banniere : PNG 8×4 ajouté pour les mesures du contrôle Image (ImageTests)
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, media[7].Content![..4]);
        var logo = media[5];
        Assert.Equal("image/png", logo.ContentType);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, logo.Content![..4]);
        Assert.Null(logo.Uri);
        Assert.Null(media[0].Content);
        Assert.Equal("image/svg+xml", media[0].ContentType);
        Assert.Equal("/ctrllib/image/images/SampleImage.svg", media[0].Uri);
        Assert.Equal("/ctrllib/modernCard/images/SampleCardImage.svg", media[3].Uri);
        // Audio, vidéo et PDF d'exemple (Content « Audio », « Video », « Pdf ») : même forme que SampleImage
        Assert.Equal(("/ctrllib/audioPlayback/media/SampleAudio.mp3", "audio/mpeg"), (media[1].Uri, media[1].ContentType));
        Assert.Equal(("/ctrllib/videoPlayback/media/SampleVideo.mp4", "video/mp4"), (media[2].Uri, media[2].ContentType));
        Assert.Equal(("/ctrllib/pdfViewer/data/SamplePdf.pdf", "application/pdf"), (media[8].Uri, media[8].ContentType));

        var sample = Assert.Single(Fixtures.Load("SharePoint").Media);
        Assert.Equal("SampleImage", sample.Name);
        Assert.Null(sample.Content);
        Assert.Empty(Fixtures.Load("Reactive").Media);
    }

    [Fact]
    public void Elements()
    {
        var app = Fixtures.Load("Runtime");
        Assert.Equal(["Accueil", "Detail", "Liste", "Galeries", "Formes", "Modernes", "Capteurs", "Documents", "Graphiques"], app.Screens);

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
    public void ComponentsAndNestedGalleries()
    {
        var app = Fixtures.Load("Runtime");
        // Instance : sa définition, Default des entrées et des fonctions de l'instance sans formule propre
        var cmpA = app.Element("cmpA");
        Assert.Equal(("CanvasComponent", "cmpCompteur"), (cmpA.Control, cmpA.Component));
        Assert.Equal("1", cmpA.Defaults["Pas"]);
        Assert.Equal("Text(V)", cmpA.Defaults["Formater"]);
        Assert.False(app.Element("cmpB").Defaults.ContainsKey("Pas"));
        // Galerie imbriquée : ses Items dans la portée de la galerie qui l'englobe
        Assert.Equal(("galSous", "galProjets"), (app.Element("galSous").ItemScope, app.Element("galSous").OuterScope));
        Assert.Null(app.Element("galProjets").OuterScope);
    }

    // Composants d'une bibliothèque (fixtures/libraries) : définitions chargées comme des composants locaux
    [Fact]
    public void LibraryComponents()
    {
        var app = Fixtures.Load("Runtime");
        var etqA = app.Element("etqA");
        Assert.Equal(("CanvasComponent", "cmpEtiquette"), (etqA.Control, etqA.Component));
        Assert.Equal("\"Bonjour\"", etqA.Formulas["Libelle"].Text);
        // Entrée sans formule sur l'instance : Default de la définition ; OutputFunction : fonction, pas propriété lisible
        Assert.Equal("\"?\"", app.Element("etqB").Defaults["Libelle"]);
        Assert.Equal("Number", etqA.Props["Longueur"]);
        Assert.Equal(("Text", "Signe"), (etqA.Functions["Encadrer"].Returns, etqA.Functions["Encadrer"].Params.Single().Name));
        // Définition et contrôles internes lus dans la bibliothèque
        Assert.Equal((ElementKind.Component, "cmpEtiquette"), (app.Element("cmpEtiquette").Kind, app.Element("cmpEtiquette").Screen));
        Assert.Equal("Len(lblEtiquette.Text)", app.Element("cmpEtiquette").Formulas["Longueur"].Text);
        Assert.Equal(("cmpEtiquette", "cmpEtiquette"), (app.Element("lblEtiquette").Parent, app.Element("lblEtiquette").Screen));
        // Autre dossier de bibliothèques (--libraries) : bibliothèque introuvable, instance opaque, sans erreur
        Assert.Null(AppLoader.Load(Fixtures.Dir("Runtime"), Path.Combine(Fixtures.Dir("Runtime"), "absent")).Element("etqA").Control);
    }

    // Définition locale et définition de bibliothèque du même nom : la locale l'emporte, une seule définition chargée
    [Fact]
    public void LocalComponentWinsOverLibrary()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "Src"));
            File.WriteAllText(Path.Combine(dir, "Src", "Ecran.pa.yaml"), """
                Screens:
                  Ecran:
                    Children:
                      - cmpX:
                          Control: CanvasComponent
                          ComponentName: cmpCommun
                          ComponentLibraryUniqueName: Lib
                """);
            File.WriteAllText(Path.Combine(dir, "Src", "Components.pa.yaml"), """
                ComponentDefinitions:
                  cmpCommun:
                    DefinitionType: CanvasComponent
                    CustomProperties:
                      Locale:
                        PropertyKind: Input
                        DataType: Text
                """);
            Directory.CreateDirectory(Path.Combine(dir, "libraries", "Lib", "Src", "Components"));
            File.WriteAllText(Path.Combine(dir, "libraries", "Lib", "Src", "Components", "cmpCommun.pa.yaml"), """
                ComponentDefinitions:
                  cmpCommun:
                    DefinitionType: CanvasComponent
                    CustomProperties:
                      DeBibliotheque:
                        PropertyKind: Input
                        DataType: Number
                """);

            var app = AppLoader.Load(dir, Path.Combine(dir, "libraries"));
            Assert.Contains("Locale", app.Element("cmpX").Props.Keys);
            Assert.DoesNotContain("DeBibliotheque", app.Element("cmpX").Props.Keys);
            Assert.Single(app.Elements, e => e.Name == "cmpCommun");
        }
        finally { Directory.Delete(dir, true); }
    }

    // Bibliothèque citée seulement par un composant d'une autre bibliothèque : lue aussi
    [Fact]
    public void NestedLibraryComponents()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "Src"));
            File.WriteAllText(Path.Combine(dir, "Src", "Ecran.pa.yaml"), """
                Screens:
                  Ecran:
                    Children:
                      - cmpA1:
                          Control: CanvasComponent
                          ComponentName: cmpA
                          ComponentLibraryUniqueName: LibA
                """);
            Directory.CreateDirectory(Path.Combine(dir, "libraries", "LibA", "Src", "Components"));
            File.WriteAllText(Path.Combine(dir, "libraries", "LibA", "Src", "Components", "cmpA.pa.yaml"), """
                ComponentDefinitions:
                  cmpA:
                    DefinitionType: CanvasComponent
                    Children:
                      - cmpB1:
                          Control: CanvasComponent
                          ComponentName: cmpB
                          ComponentLibraryUniqueName: LibB
                """);
            Directory.CreateDirectory(Path.Combine(dir, "libraries", "LibB", "Src", "Components"));
            File.WriteAllText(Path.Combine(dir, "libraries", "LibB", "Src", "Components", "cmpB.pa.yaml"), """
                ComponentDefinitions:
                  cmpB:
                    DefinitionType: CanvasComponent
                    CustomProperties:
                      Valeur:
                        PropertyKind: Input
                        DataType: Number
                """);

            var app = AppLoader.Load(dir, Path.Combine(dir, "libraries"));
            Assert.Equal(("CanvasComponent", "cmpB"), (app.Element("cmpB1").Control, app.Element("cmpB1").Component));
            Assert.Contains("Valeur", app.Element("cmpB1").Props.Keys);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void DataverseColumns()
    {
        var data = Fixtures.Load("Donnees").Data;
        var projets = data.Sources.Single(s => s.Name == "Projets pp");
        var taches = data.Sources.Single(s => s.Name == "Tâches pp");
        Assert.Equal(("pptst_ppprojetid", "pptst_nom"), (projets.PrimaryKey, projets.PrimaryName));
        var nom = projets.Columns!.Single(c => c.Name == "pptst_nom");
        Assert.True(nom.Required);
        Assert.Equal(200, nom.MaxLength);
        // Lookup : nom de sa propriété de navigation, nom logique à part
        var projet = taches.Columns!.Single(c => c.Type == ColumnType.Lookup &&c.Targets is [var t] && t == projets.LogicalName);
        Assert.NotEqual(projet.Name, projet.Logical);
        Assert.Contains(data.OptionValues[projets.Columns!.Single(c => c.Display == "Statut").OptionSet!].Values, v => v == "Actif");
    }

    [Fact]
    public void DataverseSources()
    {
        var app = Fixtures.Load("Dataverse");
        var essais = app.Data.Sources.Single(s => s.Name == "Essais pp");
        Assert.NotNull(essais.LogicalName);
        var etat = essais.Columns!.Single(c => c.Display == "État");
        Assert.Equal((ColumnType.Choice, "État (Essais pp)"), (etat.Type, etat.OptionSet));
        Assert.Contains("Ouvert", app.Data.OptionSets["État (Essais pp)"]);
        // Thème moderne : nommé dans les thèmes (avec ses réglages quand l'archive en porte), pas dans les sources ;
        // composant d'une bibliothèque absente des fixtures : connu, non typé
        Assert.Contains("PowerAppsTheme", app.Data.Themes.Select(t => t.Name));
        Assert.DoesNotContain(app.Data.Sources, s => s.Name == "PowerAppsTheme");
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
