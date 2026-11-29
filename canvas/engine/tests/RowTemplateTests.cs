// Contrôles à modèle de ligne sans enfant YAML (ModernAvatarGroup, ModernCardGallery) : leurs formules en ThisItem.*
// (ItemName, Title…) sont publiées par ligne, comme les contrôles d'un modèle de galerie — clé `nom.propriété#ligne`.
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class RowTemplateTests
{
    [Fact]
    public async Task ItemFormulasPublishedPerRow()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        FormulaValue? name = null, title = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Rows.TryGetValue("avgModerne", out var avg) && avg.Length > 0)
                batch.Props.TryGetValue($"avgModerne.ItemName#{avg[0]}", out name);
            if (batch.Rows.TryGetValue("cdgModerne", out var cdg) && cdg.Length > 0)
                batch.Props.TryGetValue($"cdgModerne.Title#{cdg[0]}", out title);
        };
        await runtime.StartOnAsync("Modernes");
        Assert.Equal("Ava Chen", Assert.IsType<StringValue>(name).Value);
        Assert.Equal("Watercolor Wonders", Assert.IsType<StringValue>(title).Value); // ModernCardGallerySample, défaut de Items
    }

    // Galerie de cartes : chaque clic joue OnSelect, même sur une carte déjà choisie ; OnChange seulement quand la
    // sélection change (relevé : select=1 change=1, re-clic select=2 change=1, autre carte select=3 change=2)
    [Fact]
    public async Task CardGalleryEvents()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        string[] rows = [];
        runtime.OnUpdate = batch => { if (batch.Rows.TryGetValue("cdgModerne", out var r)) rows = r; };
        await runtime.StartOnAsync("Modernes");
        Assert.Equal(new[] { "0", "0" }, new[] { await Eval("cdgSelect"), await Eval("cdgChange") });
        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[0]]));
        Assert.Equal(new[] { "1", "1" }, new[] { await Eval("cdgSelect"), await Eval("cdgChange") });
        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[0]]));
        Assert.Equal(new[] { "2", "1" }, new[] { await Eval("cdgSelect"), await Eval("cdgChange") });
        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[1]]));
        Assert.Equal(new[] { "3", "2" }, new[] { await Eval("cdgSelect"), await Eval("cdgChange") });

        async Task<string> Eval(string name) => (await runtime.EvalAsync(null, $"Text({name})", false, null)).ToObject()?.ToString() ?? "";
    }

    // Table OneGrid avec source : ses TableDataField sont des colonnes (en-tête FieldDisplayName, cellule Text du champ par
    // ligne, selon FieldType) ; Selected blank avant tout clic ; sélection multiple : Selected la dernière ajoutée, OnSelect
    // seulement à une ligne sélectionnée ; tri par FieldName, vides en premier en croissant
    [Fact]
    public async Task OneGridColumnsAndSelection()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        string[] rows = [], total = [];
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch =>
        {
            if (batch.Rows.TryGetValue("oneGridSource", out var r)) rows = r;
            if (batch.Texts.TryGetValue("oneGridSource", out var t)) total = t;
            foreach (var (k, v) in batch.Props) props[k] = v;
        };
        await runtime.StartOnAsync("Modernes");
        Assert.Equal(3, rows.Length);
        Assert.Equal(["3"], total); // total de lignes, pour le pied
        Assert.Equal("Budget", ((StringValue)props["colBudget.FieldDisplayName"]).Value);
        Assert.Equal("rel_002", ((StringValue)props[$"colNom.Text#{rows[1]}"]).Value);
        Assert.Equal("850.5", ((StringValue)props[$"colBudget.Text#{rows[1]}"]).Value);
        Assert.Equal("$", ((StringValue)props["colBudget.FieldType"]).Value);
        Assert.Equal("2026-12-15T00:00:00", ((StringValue)props[$"colFin.Text#{rows[1]}"]).Value);
        Assert.Equal("", ((StringValue)props[$"colBudget.Text#{rows[2]}"]).Value);
        Assert.Equal("", ((StringValue)props[$"colFin.Text#{rows[2]}"]).Value);
        Assert.Equal("A, D",((StringValue)props[$"colTags.Text#{rows[0]}"]).Value);
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.IsType<BlankValue>(await runtime.EvalAsync(null, "oneGridSource.Selected", false, null));
        Assert.Null(await runtime.PickAsync("oneGridSource", [rows[1]]));
        Assert.Equal("rel_002", await Eval("oneGridSource.Selected.Nom"));
        Assert.Equal(1d, await Eval("varOneGridSelect"));
        Assert.Null(await runtime.PickAsync("oneGridSource", [rows[1], rows[0]]));
        Assert.Equal("rel_001", await Eval("oneGridSource.Selected.Nom"));
        Assert.Equal(2d, await Eval("CountRows(oneGridSource.SelectedItems)"));
        Assert.Equal(1d, await Eval("varOneGridSelect"));
        Assert.Null(await runtime.PickAsync("oneGridSource", [rows[0]]));
        Assert.Equal(2d, await Eval("varOneGridSelect"));
        var nom = (string row) => ((StringValue)props[$"colNom.Text#{row}"]).Value;
        Assert.Null(await runtime.SortAsync("oneGridSource", "colBudget", false));
        Assert.Equal(["rel_003", "rel_002", "rel_001"], rows.Select(nom));
        Assert.Null(await runtime.SortAsync("oneGridSource", "colBudget", true));
        Assert.Equal(["rel_001", "rel_002", "rel_003"], rows.Select(nom));
    }

    // Lecteur de codes-barres : Barcodes vide avant tout scan ; codes lus → Barcodes (Value, Type), OnScan puis OnChange ;
    // aucun code (annulé) → OnCancel, Barcodes inchangé
    [Fact]
    public async Task BarcodeReaderScan()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        async Task<FormulaValue> Eval(string formula) => await runtime.EvalAsync(null, formula, false, null);
        Assert.Equal(0d, (await Eval("CountRows(bcrLecteur.Barcodes)")).ToObject());
        Assert.Null(await runtime.ScanAsync("bcrLecteur", [("4006381333931", "Ean")]));
        Assert.Equal("4006381333931/Ean", ((StringValue)await Eval("varScan")).Value);
        Assert.Equal(1d, (await Eval("varScanChange")).ToObject());
        Assert.Equal(1d, (await Eval("CountRows(bcrLecteur.Barcodes)")).ToObject());
        Assert.Null(await runtime.ScanAsync("bcrLecteur", []));
        Assert.Equal(true, (await Eval("varScanAnnule")).ToObject());
        Assert.Equal("4006381333931", ((StringValue)await Eval("First(bcrLecteur.Barcodes).Value")).Value);
    }

    // Scanneur legacy (Barcode) : Text vide sans scan (relevé), puis le dernier code lu
    [Fact]
    public async Task BarcodeLegacyScan()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        Assert.Equal("", (await runtime.EvalAsync(null, "bcdLegacy.Text", false, null)).ToObject() ?? "");
        Assert.Null(await runtime.ScanAsync("bcdLegacy", [("012345678905", "Upc")]));
        Assert.Equal("012345678905", ((StringValue)await runtime.EvalAsync(null, "bcdLegacy.Text", false, null)).Value);
    }

    // Caméra : flux (relevé) — Stream reçoit l'image du navigateur, OnStream à chaque image, AvailableDevices (Name, Id)
    [Fact]
    public async Task CameraStream()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Capteurs");
        async Task<FormulaValue> Eval(string formula) => await runtime.EvalAsync(null, formula, false, null);
        Assert.Equal(0d, (await Eval("CountRows(camPhoto.AvailableDevices)")).ToObject());
        Assert.Null(await runtime.StreamAsync("camPhoto", "data:image/png;base64,AAAA", [("Integrated Webcam (0c45:6a09)", "0")]));
        Assert.Equal("data:image/png;base64,AAAA", (await Eval("camPhoto.Stream")).ToObject());
        Assert.Equal(1d, (await Eval("varStreams")).ToObject());
        Assert.Equal(1d, (await Eval("CountRows(camPhoto.AvailableDevices)")).ToObject());
        Assert.Equal("Integrated Webcam (0c45:6a09)", (await Eval("First(camPhoto.AvailableDevices).Name")).ToObject());
        Assert.Equal("0", (await Eval("First(camPhoto.AvailableDevices).Id")).ToObject());
        // Image suivante sans liste : la liste reste, Stream suit
        Assert.Null(await runtime.StreamAsync("camPhoto", "data:image/png;base64,BBBB", null));
        Assert.Equal(2d, (await Eval("varStreams")).ToObject());
        Assert.Equal(1d, (await Eval("CountRows(camPhoto.AvailableDevices)")).ToObject());
        Assert.Equal("data:image/png;base64,BBBB", (await Eval("camPhoto.Stream")).ToObject());
    }

    // Caméra : Photo vide sans photo ; un clic dépose la photo (data URI) puis joue OnSelect ; sans flux, Photo vide (relevé)
    [Fact]
    public async Task CameraPhoto()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        async Task<FormulaValue> Eval(string formula) => await runtime.EvalAsync(null, formula, false, null);
        Assert.Equal("", (await Eval("camPhoto.Photo")).ToObject());
        Assert.Null(await runtime.FilesAsync("camPhoto", [("", "data:image/png;base64,iVBORw0KGgo=")]));
        Assert.Equal("data:image/png;base64,iVBORw0KGgo=", (await Eval("camPhoto.Photo")).ToObject());
        Assert.Equal(1d, (await Eval("varPhotos")).ToObject());
        Assert.Null(await runtime.FilesAsync("camPhoto", []));
        Assert.Equal("", (await Eval("camPhoto.Photo")).ToObject());
    }

    // Stylet : chaque trait dépose le dessin (data URI PNG) dans Image ; RecognizedText porte le message du player web
    [Fact]
    public async Task PenInputImage()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        Assert.Equal("La reconnaissance n’est pas prise en charge sur cette plateforme.",
            (await runtime.EvalAsync(null, "penSignature.RecognizedText", false, null)).ToObject());
        Assert.Null(await runtime.FilesAsync("penSignature", [("", "data:image/png;base64,iVBORw0KGgo=")]));
        Assert.Equal("data:image/png;base64,iVBORw0KGgo=", (await runtime.EvalAsync(null, "penSignature.Image", false, null)).ToObject());
    }

    // Stylet natif : idle avant capture ; validée → Result et ok ; annulée → Result vide et cancelled
    [Fact]
    public async Task NativePenInputCapture()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartOnAsync("Capteurs");
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal("idle", await Eval("npiDessin.Status"));
        Assert.Equal("", await Eval("npiDessin.Result"));
        Assert.Null(await runtime.FilesAsync("npiDessin", [("", "data:image/png;base64,iVBORw0KGgo=")]));
        Assert.Equal("data:image/png;base64,iVBORw0KGgo=", await Eval("npiDessin.Result"));
        Assert.Equal("ok", await Eval("npiDessin.Status"));
        Assert.Null(await runtime.FilesAsync("npiDessin", []));
        Assert.Equal("", await Eval("npiDessin.Result"));
        Assert.Equal("cancelled", await Eval("npiDessin.Status"));
        Assert.Equal("", await Eval("npiDessin.ErrorCode"));
    }

    // Microphone : démarrer joue OnStart ; arrêter dépose l'enregistrement (data URI) dans Audio puis joue OnStop
    [Fact]
    public async Task MicrophoneRecord()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Null(await runtime.RecordAsync("micEnreg", null));
        Assert.Equal(1d, await Eval("varMicStart"));
        Assert.Null(await runtime.RecordAsync("micEnreg", "data:audio/webm;base64,GkXfo0=="));
        Assert.Equal(1d, await Eval("varMicStop"));
        Assert.Equal("data:audio/webm;base64,GkXfo0==", await Eval("micEnreg.Audio"));
    }

    // Géolocalisation : sorties initiales (forme relevée, trackingStatus « stopped ») ; une position reçue de l'UI les remplace,
    // convertie au type de chaque sortie ; une clé inconnue est ignorée
    [Fact]
    public async Task GeolocationOutputs()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        async Task<object?> Eval(string formula) => (await runtime.EvalAsync(null, formula, false, null)).ToObject();
        Assert.Equal(0d, await Eval("geoSuivi.latitude"));
        Assert.Equal(false, await Eval("geoSuivi.isTracking"));
        Assert.Equal("stopped", await Eval("geoSuivi.trackingStatus"));
        Assert.Null(await Eval("geoSuivi.foregroundPermission"));
        Assert.Null(await runtime.LocateAsync("geoSuivi", new Dictionary<string, FormulaValue>
        {
            ["latitude"] = FormulaValue.New(48.1173), ["longitude"] = FormulaValue.New(-1.6778), ["isTracking"] = FormulaValue.New(true),
            ["trackingStatus"] = FormulaValue.New("tracking"), ["foregroundPermission"] = FormulaValue.New(true), ["inconnue"] = FormulaValue.New(1),
        }));
        Assert.Equal(48.1173, await Eval("geoSuivi.latitude"));
        Assert.Equal(true, await Eval("geoSuivi.isTracking"));
        Assert.Equal("tracking", await Eval("geoSuivi.trackingStatus"));
    }

    // GroupBy de la galerie de cartes : une formule en ThisItem, évaluée et publiée par carte
    [Fact]
    public async Task CardGalleryGroupByPerRow()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var groups = new List<string>();
        runtime.OnUpdate = batch =>
        {
            if (!batch.Rows.TryGetValue("cdgModerne", out var rows)) return;
            groups.Clear();
            foreach (var row in rows)
                if (batch.Props.TryGetValue($"cdgModerne.GroupBy#{row}", out var g)) groups.Add(((StringValue)g).Value);
        };
        await runtime.StartOnAsync("Modernes");
        Assert.Equal(["Watercolor", "Digital", "Acrylic", "Mixed media", "Digital", "Watercolor"], groups);
    }

    // Galerie de cartes (relevé) : Selected et SelectedItems blank avant tout choix ; ensuite SelectedItems dans l'ordre des
    // clics (l'UI envoie l'ensemble choisi), Selected la dernière ajoutée, gardée quand une autre est retirée
    [Fact]
    public async Task CardGallerySelection()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        string[] rows = [];
        runtime.OnUpdate = batch => { if (batch.Rows.TryGetValue("cdgModerne", out var r)) rows = r; };
        await runtime.StartOnAsync("Modernes");
        async Task<FormulaValue> Eval(string formula) => await runtime.EvalAsync(null, formula, false, null);
        Assert.IsType<BlankValue>(await Eval("cdgModerne.Selected"));
        Assert.IsType<BlankValue>(await Eval("cdgModerne.SelectedItems"));

        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[1]]));
        Assert.Equal("Sketch & Story", ((StringValue)await Eval("cdgModerne.Selected.Title")).Value);
        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[1], rows[0], rows[2]]));
        Assert.Equal("Sketch & Story;Watercolor Wonders;Abstract Study;", ((StringValue)await Eval("Concat(cdgModerne.SelectedItems, Title & \";\")")).Value);
        Assert.Equal("Abstract Study", ((StringValue)await Eval("cdgModerne.Selected.Title")).Value);
        Assert.Null(await runtime.PickAsync("cdgModerne", [rows[1], rows[2]]));
        Assert.Equal("Abstract Study", ((StringValue)await Eval("cdgModerne.Selected.Title")).Value);
    }

    // Images des données d'exemple (chemins /ctrllib/… de ModernCardGallerySample) : l'image de remplacement de l'hôte
    // (RunContext.SampleUrl), blank s'il n'en a pas ; sans hôte (pas de MediaUrl), le chemin tel quel
    [Theory]
    [InlineData(true, "http://hote/ctrllib/modernCard/images/SampleCardImage.svg")]
    [InlineData(false, null)]
    public async Task SampleImagesFromHost(bool known, string? expected)
    {
        var context = RunContext.Empty with
        {
            MediaUrl = name => $"http://hote/media/{name}",
            SampleUrl = path => known ? $"http://hote{path}" : null,
        };
        var runtime = new Runtime(Fixtures.Load("Runtime"), context: context);
        FormulaValue? image = null;
        runtime.OnUpdate = batch =>
        {
            if (batch.Rows.TryGetValue("cdgModerne", out var cdg) && cdg.Length > 0)
                batch.Props.TryGetValue($"cdgModerne.Image#{cdg[0]}", out image);
        };
        await runtime.StartOnAsync("Modernes");
        if (expected == null) Assert.IsType<BlankValue>(image);
        else Assert.Equal(expected, Assert.IsType<StringValue>(image).Value);
    }
}