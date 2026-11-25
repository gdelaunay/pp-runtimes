// Réactivité (Execution/Runtime.Recalc) : valeurs envoyées à l'UI à l'écoute après chaque action, coût d'une action
using System.Text.Json.Nodes;
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Hosting;

namespace PpCanvas.Tests;

public class RecalcTests
{
    // Valeurs envoyées pendant l'action, par clé ; écran affiché sous « Screen »
    static async Task<Dictionary<string, string>> Updates(Runtime runtime, Func<Task> action)
    {
        var updates = new Dictionary<string, string>();
        runtime.OnUpdate = batch =>
        {
            if (batch.Screen != null) updates["Screen"] = batch.Screen;
            foreach (var (name, value) in batch.Props) updates[name] = value switch
            {
                StringValue s => s.Value,
                OptionSetValue o => o.Option,
                _ => value.ToObject()?.ToString() ?? "",
            };
        };
        await action();
        return updates;
    }

    // Lots envoyés pendant l'action
    static async Task<List<Publication>> Batches(Runtime runtime, Func<Task> action)
    {
        var batches = new List<Publication>();
        runtime.OnUpdate = batches.Add;
        await action();
        return batches;
    }

    static Task Step(Runtime runtime, string formula) => runtime.EvalAsync(null, formula, true, null);

    // UI à l'écoute dès le démarrage
    static async Task<Runtime> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime")) { OnUpdate = _ => { } };
        await runtime.StartAsync();
        return runtime;
    }

    // Au démarrage, tout l'écran ; ensuite, seulement ce qui change
    [Fact]
    public async Task ScreenThenChanges()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var start = await Updates(runtime, () => runtime.StartAsync());
        Assert.Equal("Tâches (2) — Ana — 1", start["lblTitre.Text"]);
        Assert.Equal("Nouvelle", start["txtNom.Text"]);
        Assert.Equal("Accueil", start["Screen"]);

        Assert.Equal(new Dictionary<string, string> { ["txtNom.Text"] = "Alpha" },
            await Updates(runtime, () => Step(runtime, "SetProperty(txtNom.Text, \"Alpha\")")));
    }

    // Size omis du YAML : la valeur du player, quel que soit le thème (relevé), pas celle de la doc (21, 24)
    [Fact]
    public async Task ClassicSizeDefaults()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        var start = await Updates(runtime, () => runtime.StartAsync());
        Assert.Equal("13", start["lblTitre.Size"]);
        Assert.Equal("13", start["txtNom.Size"]);
        Assert.Equal("15", start["btnAjouter.Size"]);
        Assert.Equal("Semibold", start["btnAjouter.FontWeight"]);
        // Effacés dans Studio (`Size: =`) : blank, le front rend alors la taille et la graisse du player (10, Regular)
        Assert.Equal("", start["btnDetail.Size"]);
        Assert.Equal("", start["btnDetail.FontWeight"]);
    }

    // Layout publié : dimensions de l'app et de l'écran, qui remplit l'app. En Fixe, une taille rapportée par l'hôte ne change
    // rien (c'est lui qui met à l'échelle). La fixture pose [300, 500, 640] et son écran fait 640 de large : un seuil exactement
    // à la largeur compte comme au-dessus (Screen.Size = 1 + CountRows − CountIf(Value >= Width)), donc 3 ; le relevé confirme
    // ce comportement au seuil, en Fixe comme en Réactif
    [Fact]
    public async Task LayoutPublished()
    {
        var fixe = new Runtime(Fixtures.Load("Runtime"));
        var start = await Updates(fixe, () => fixe.StartAsync());
        Assert.Equal("640", start["App.Width"]);
        Assert.Equal("1136", start["App.Height"]);
        Assert.Equal("640", start["App.DesignWidth"]);
        Assert.Equal("640", start["Accueil.Width"]);
        Assert.Equal("3", start["Accueil.Size"]);
        Assert.Equal("Vertical", start["Accueil.Orientation"]);
        // Les seuils du type d'app, ou ceux que l'app pose, sont lisibles dans les formules (une colonne Value)
        Assert.Equal(3d, ((NumberValue)await fixe.EvalAsync(null, "CountRows(App.SizeBreakpoints)", true, null)).Value);
        Assert.Empty(await Updates(fixe, () => fixe.ResizeAsync(1000, 700)));
    }

    // Seuils par défaut d'après le type d'app (DocumentAppType de l'export, valeurs relevées des contrôles publiés) : tablette ou
    // web [600, 900, 1200] — 1366 × 768 à ExtraLarge et Horizontal ; téléphone [1200, 1800, 2400], doublés car ses coordonnées le
    // sont — 640 × 1136 à Small et Vertical
    [Theory]
    [InlineData("SharePoint", "4", "Horizontal")]
    [InlineData("Dataverse", "1", "Vertical")]
    public async Task DefaultBreakpointsByAppType(string app, string size, string orientation)
    {
        var runtime = new Runtime(Fixtures.Load(app));
        var start = await Updates(runtime, () => runtime.StartAsync());
        Assert.Equal(size, start[$"{runtime.CurrentScreen}.Size"]);
        Assert.Equal(orientation, start[$"{runtime.CurrentScreen}.Orientation"]);
    }

    // Égalité des dimensions (Carre, 800 × 800 en Fixe) : la formule par défaut d'un export Studio rend Horizontal quand
    // Width = Height, là où la doc (« Horizontal si Width > Height ») dirait Vertical ; seuils [600, 900, 1200] → taille 2
    [Fact]
    public async Task SquareScreen()
    {
        var square = new Runtime(Fixtures.Load("Carre"));
        var start = await Updates(square, () => square.StartAsync());
        Assert.Equal("800", start["Ecran.Width"]);
        Assert.Equal("Horizontal", start["Ecran.Orientation"]);
        Assert.Equal("2", start["Ecran.Size"]);
    }

    // En Réactif (fixture Reactive, 640 × 900 pour tablette ou web), App.Width/Height suivent l'hôte, Screen.Width/Height avec
    // par Max(App.Width, App.MinScreenWidth), et ce qui en dépend est republié : taille et orientation de l'écran
    [Fact]
    public async Task ResponsiveResize()
    {
        var runtime = new Runtime(Fixtures.Load("Reactive"));
        var start = Assert.Single(await Batches(runtime, () => runtime.StartAsync()));
        Assert.Equal(640d, start.Props["App.Width"].ToObject());
        Assert.Equal(640d, start.Props["Ecran.Width"].ToObject());
        Assert.Equal(600d, start.Props["lblLargeur.Width"].ToObject());
        Assert.Equal(2d, start.Props["Ecran.Size"].ToObject());
        Assert.Equal("Vertical", ((OptionSetValue)start.Props["Ecran.Orientation"]).Option);

        var resized = Assert.Single(await Batches(runtime, () => runtime.ResizeAsync(1000, 700)));
        Assert.Equal(1000d, resized.Props["App.Width"].ToObject());
        Assert.Equal(700d, resized.Props["Ecran.Height"].ToObject());
        Assert.Equal(960d, resized.Props["lblLargeur.Width"].ToObject());
        Assert.Equal(3d, resized.Props["Ecran.Size"].ToObject());
        Assert.Equal("Horizontal", ((OptionSetValue)resized.Props["Ecran.Orientation"]).Option);
        Assert.DoesNotContain("App.DesignWidth", resized.Props.Keys);

        // Sous le minimum de l'app (320 pour une app pour tablette ou web) : App.Width suit l'hôte, l'écran s'arrête au minimum
        var narrow = Assert.Single(await Batches(runtime, () => runtime.ResizeAsync(200, 600)));
        Assert.Equal(200d, narrow.Props["App.Width"].ToObject());
        Assert.Equal(320d, narrow.Props["Ecran.Width"].ToObject());
        Assert.Equal(1d, narrow.Props["Ecran.Size"].ToObject());
    }

    // Image d'une app : le nom d'un média de l'app est publié tel quel sans hôte, et comme l'URL que l'hôte lui donne (le moteur
    // ne construit pas d'URL, il applique RunContext.MediaUrl) ; une URL passe telle quelle. Le défaut du contrôle Image,
    // SampleImage, compile (nom déclaré) et, sans fichier à servir, arrive blank avec un hôte
    [Fact]
    public async Task MediaPublished()
    {
        var app = Fixtures.Load("Runtime");
        var sansHote = new Runtime(app);
        var brut = await Updates(sansHote, () => sansHote.StartAsync());
        Assert.Equal("logo", brut["imgLogo.Image"]);
        Assert.Equal("https://example.com/logo.png", brut["imgSite.Image"]);
        Assert.Equal("SampleImage", brut["imgDefaut.Image"]);

        var avecHote = new Runtime(app, null, RunContext.Empty with { MediaUrl = name => $"http://localhost:5180/media/{name}" });
        var hosted = await Updates(avecHote, () => avecHote.StartAsync());
        Assert.Equal("http://localhost:5180/media/logo", hosted["imgLogo.Image"]);
        Assert.Equal("http://localhost:5180/media/Mon Logo été", hosted["imgAccent.Image"]);
        Assert.Equal("https://example.com/logo.png", hosted["imgSite.Image"]);
        Assert.Equal("", hosted["imgDefaut.Image"]);
    }

    // Collect dans une collection lue par une formule nommée, elle-même lue par un libellé ; Reset d'une saisie
    [Fact]
    public async Task WriteReachesDependents()
    {
        var runtime = await Started();
        await Step(runtime, "SetProperty(txtNom.Text, \"Alpha\")");
        Assert.Equal(new Dictionary<string, string> { ["lblTitre.Text"] = "Tâches (3) — Ana — 1", ["txtNom.Text"] = "Nouvelle" },
            await Updates(runtime, () => Step(runtime, "Select(btnAjouter)")));
    }

    // Valeurs d'une propriété de contrôle de galerie, ligne par ligne (clé : propriété, puis identité des lignes)
    static string[] InRows(Dictionary<string, string> updates, string property) =>
        [.. updates.Where(u => u.Key.StartsWith(property + "#", StringComparison.Ordinal)).Select(u => u.Value)];

    // Nouvel écran : tout est envoyé, contrôles de galerie ligne par ligne ; puis la sélection d'une ligne
    [Fact]
    public async Task GalleryRows()
    {
        var runtime = await Started();
        var screen = await Updates(runtime, () => Step(runtime, "Navigate(Liste)"));
        Assert.Equal("Liste", screen["Screen"]);
        Assert.Equal(["Écrire *", "Relire"], InRows(screen, "lblNom.Text"));
        Assert.Equal(["P1 : 2", "P2 : 1"], InRows(screen, "lblCompte.Text"));
        Assert.Equal(["a", "b", "c"], InRows(screen, "txtSous.Text"));

        var selected = await Updates(runtime, () => Step(runtime, "Select(galTaches, 2)"));
        Assert.Equal(["Écrire", "Relire *"], InRows(selected, "lblNom.Text"));
        Assert.Equal("Relire", selected["txtCarteNom.Text"]);
    }

    // Une ligne garde son nom quand sa position change : une suppression avant elle ne renvoie pas ses valeurs
    [Fact]
    public async Task GalleryRowKeepsItsName()
    {
        var runtime = await Started();
        await Step(runtime, "Navigate(Galeries)");
        var removed = await Updates(runtime, () => Step(runtime, "Remove(colItems, First(colItems))"));
        Assert.Empty(InRows(removed, "lblItem.Text"));
    }

    // Événements de l'UI : saisie seule, puis OnChange (OnCheck) ; un lot par action
    [Fact]
    public async Task InputThenChange()
    {
        var runtime = await Started();
        await Step(runtime, "Navigate(Liste)");
        var input = await Batches(runtime, async () => Assert.Null(await runtime.InputAsync("chkUrgent.Value", FormulaValue.New(true))));
        Assert.Equal("True", Assert.Single(input).Props["chkUrgent.Value"].ToObject()!.ToString());
        Assert.IsType<BlankValue>(await runtime.EvalAsync(null, "urgent", false, null));
        Assert.Null(await runtime.ChangeAsync("chkUrgent"));
        Assert.Equal(true, (await runtime.EvalAsync(null, "urgent", false, null)).ToObject());
        Assert.NotNull(await runtime.InputAsync("chkUrgent", FormulaValue.New(true)));
        Assert.NotNull(await runtime.SelectAsync("lblItem#@999"));
    }

    // OnChange venu de l'UI : seulement si la sortie a changé depuis le dernier, ou depuis l'entrée ; l'entrée changée par l'app
    // remplace la saisie, sans OnChange (relevé dans Studio)
    [Fact]
    public async Task ChangeOnlyWhenChanged()
    {
        var runtime = await Started();
        await Step(runtime, "Navigate(Galeries)");
        async Task<object?> Changes() => (await runtime.EvalAsync(null, "nChange", false, null)).ToObject();
        Assert.Null(await runtime.ChangeAsync("txtDefaut"));
        Assert.Equal(0d, await Changes());
        await runtime.InputAsync("txtDefaut.Text", FormulaValue.New("x"));
        await runtime.ChangeAsync("txtDefaut");
        await runtime.ChangeAsync("txtDefaut");
        Assert.Equal(1d, await Changes());
        var replaced = await Updates(runtime, () => Step(runtime, "Set(varDefaut, \"ab\")"));
        Assert.Equal("ab", replaced["txtDefaut.Text"]);
        await runtime.ChangeAsync("txtDefaut");
        Assert.Equal(1d, await Changes());
    }

    // Contrôle de modèle de galerie : une valeur indépendante de la ligne (défaut constant, formule sans ThisItem) est publiée une
    // fois, sans ligne, et republiée une fois quand elle change ; les autres, ligne par ligne
    [Fact]
    public async Task TemplateValuesOnce()
    {
        var runtime = await Started();
        var screen = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Galeries)")));
        Assert.Contains("lblItem.Align", screen.Props.Keys);
        Assert.Equal("#000000ff", Hosting.JsonValues.ToJson(screen.Props["lblItem.Color"])!.GetValue<string>());
        Assert.DoesNotContain(screen.Props.Keys, k => k.StartsWith("lblItem.Color#", StringComparison.Ordinal) || k.StartsWith("lblItem.Align#", StringComparison.Ordinal));
        Assert.Equal(5, screen.Props.Keys.Count(k => k.StartsWith("lblItem.Text#", StringComparison.Ordinal)));
        var sorted = Assert.Single(await Batches(runtime, () => Step(runtime, "Set(varDesc, true)")));
        Assert.Equal("#ff0000ff", Hosting.JsonValues.ToJson(sorted.Props["lblItem.Color"])!.GetValue<string>());
        Assert.DoesNotContain(sorted.Props.Keys, k => k.StartsWith("lblItem.", StringComparison.Ordinal) && k.Contains('#'));
    }

    // Composant dans une ligne de galerie : ses contrôles internes ligne par ligne (clé : instance, contrôle, ligne), et
    // ciblables par un événement
    [Fact]
    public async Task ComponentInGalleryRow()
    {
        var runtime = await Started();
        var screen = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Galeries)")));
        var ids = screen.Rows["galItems"];
        Assert.Equal(["10", "20", "30", "40", "50"], ids.Select(id => screen.Props[$"cmpLigne/lblValeur.Text#{id}"].ToObject()));
        var selected = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.SelectAsync($"cmpLigne/lblValeur#{ids[2]}"))));
        Assert.Equal([ids[2]], selected.Selected["galItems"]);
        Assert.Empty(selected.Props);
    }

    // Listes : lignes de Items et sélection par identité ; choix depuis l'UI (une ligne, plusieurs pour une liste à choix multiple)
    [Fact]
    public async Task ListPick()
    {
        var runtime = await Started();
        var screen = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Liste)")));
        var statuts = screen.Rows["ddStatut"];
        Assert.Equal([statuts[1]], screen.Selected["ddStatut"]);
        Assert.Single(screen.Selected["cmbTaches"]);
        Assert.Contains("ddStatut.Items", screen.Props.Keys);
        // Items publié avec son schéma (« Table » nu inféré), pas en erreur
        Assert.Equal(["Ouvert", "Fermé"], Assert.IsAssignableFrom<TableValue>(screen.Props["ddStatut.Items"]).Rows
            .Select(r => ((StringValue)Assert.IsAssignableFrom<RecordValue>(r.Value).GetField("Value")).Value));
        Assert.DoesNotContain("ddStatut.Selected", screen.Props.Keys);

        var picked = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.PickAsync("ddStatut", [statuts[0]]))));
        Assert.Equal([statuts[0]], picked.Selected["ddStatut"]);
        Assert.Equal("Ouvert", picked.Props["lblStatut.Text"].ToObject());

        var taches = screen.Rows["cmbTaches"];
        var both = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.PickAsync("cmbTaches", taches))));
        Assert.Equal(taches, both.Selected["cmbTaches"]);
        Assert.NotNull(await runtime.PickAsync("ddStatut", ["@inconnu"]));
    }

    // Lignes d'une galerie par identité : clic dans une ligne (sa suppression), sélection d'une ligne, saisie dans une galerie
    // imbriquée ; seules les lignes et la valeur changée sont envoyées
    [Fact]
    public async Task GalleryEvents()
    {
        var runtime = await Started();
        var screen = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Galeries)")));
        var ids = screen.Rows["galItems"];
        Assert.Equal(5, ids.Length);

        var removed = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.SelectAsync("btnSupprLigne#" + ids[1]))));
        Assert.Equal([ids[0], .. ids[2..]], removed.Rows["galItems"]);
        Assert.DoesNotContain(removed.Props.Keys, k => k.StartsWith("lblItem.", StringComparison.Ordinal));

        var selected = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.SelectAsync("galItems#" + ids[3]))));
        Assert.Equal([ids[3]], selected.Selected["galItems"]);

        var liste = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Liste)")));
        var projet = liste.Rows.Keys.First(k => k.StartsWith("galSous#", StringComparison.Ordinal));
        var sous = liste.Rows[projet][0];
        var typed = Assert.Single(await Batches(runtime, async () => Assert.Null(await runtime.InputAsync($"txtSous.Text{projet[7..]}#{sous}", FormulaValue.New("z")))));
        Assert.Equal($"txtSous.Text{projet[7..]}#{sous}", Assert.Single(typed.Props).Key);
    }

    // Fenêtre d'une galerie : toutes les identités, les valeurs des lignes visibles et de la marge seulement ; défilement : les
    // lignes entrées
    [Fact]
    public async Task GalleryWindow()
    {
        var runtime = await Started();
        await Step(runtime, "ClearCollect(colItems, ForAll(Sequence(120), {Id: Value, Nom: Text(Value, \"000\")}))");
        static int Labels(Publication batch) => batch.Props.Keys.Count(k => k.StartsWith("lblItem.Text#", StringComparison.Ordinal));
        var screen = Assert.Single(await Batches(runtime, () => Step(runtime, "Navigate(Galeries)")));
        Assert.Equal(120, screen.Rows["galItems"].Length);
        Assert.Equal(Runtime.DefaultWindow + Runtime.WindowMargin, Labels(screen));
        // Lignes 100 à 119, et la marge avant elles : 90 à 119
        var scrolled = Assert.Single(await Batches(runtime, () => runtime.ViewportAsync("galItems", 100, 50)));
        Assert.Equal(30, Labels(scrolled));
        Assert.Empty(scrolled.Rows);
    }

    // App Donnees, avec <count> lignes de la table 'Projets pp' (galerie galProjets, libellé lblProjet) et sa limite de lignes
    // de données ; non démarrée
    static Runtime Tables(int count, int rowLimit = 500)
    {
        var app = Fixtures.Load("Donnees");
        app = app with { Data = app.Data with { RowLimit = rowLimit } };
        var rows = Enumerable.Range(1, count).Select(i => (IReadOnlyDictionary<string, object>)new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["pptst_ppprojetid"] = Guid.NewGuid(),
            ["pptst_nom"] = $"PAG {i:000}",
        }).ToList();
        return new Runtime(app, null, RunContext.Empty with
        {
            Data = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object>>>(StringComparer.Ordinal) { ["Projets pp"] = rows },
        })
        { Verify = true };
    }

    // Table OneGrid sur une table de l'app : 100 lignes chargées, mais son pied compte toute la source (relevé : 307 lignes
    // affichées au pied, 26 chargées)
    [Fact]
    public async Task OneGridFooterCountsSource()
    {
        var runtime = Tables(150);
        await runtime.StartAsync();
        var shown = await Batches(runtime, () => runtime.EvalAsync(null, "Navigate(Tableau)", true, null));
        var screen = Assert.Single(shown, b => b.Screen == "Tableau");
        Assert.Equal(100, screen.Rows["tblProjets"].Length);
        Assert.Equal(["150"], screen.Texts["tblProjets"]);
    }

    // Galerie sur une table : 100 lignes chargées, puis 100 de plus quand la fenêtre approche de la fin (relevé dans Studio).
    // La table, elle, garde toutes ses lignes
    [Fact]
    public async Task GalleryPaging()
    {
        var runtime = Tables(150);
        static int Labels(Publication batch) => batch.Props.Keys.Count(k => k.StartsWith("lblProjet.Text#", StringComparison.Ordinal));
        async Task<double> Loaded() => (await runtime.EvalAsync(null, "galProjets.AllItemsCount", false, null)).ToObject() is double n ? n : -1;

        var screen = Assert.Single(await Batches(runtime, () => runtime.StartAsync()));
        Assert.Equal("Projets", screen.Screen);
        Assert.Equal(100, screen.Rows["galProjets"].Length);
        Assert.Equal(Runtime.DefaultWindow + Runtime.WindowMargin, Labels(screen));
        Assert.Equal(100d, await Loaded());
        Assert.Equal(100d, (await runtime.EvalAsync(null, "CountRows(galProjets.AllItems)", false, null)).ToObject());
        Assert.Equal(150d, (await runtime.EvalAsync(null, "CountRows('Projets pp')", false, null)).ToObject());

        // Fenêtre dans le premier paquet : les lignes entrées dans la fenêtre, sans paquet chargé en plus
        var moved = Assert.Single(await Batches(runtime, () => runtime.ViewportAsync("galProjets", 20, 50)));
        Assert.Empty(moved.Rows);
        Assert.Equal(30, Labels(moved)); // lignes 50 à 79 (fenêtre et marge : 10 à 79)
        Assert.Equal(100d, await Loaded());

        // Fenêtre à 20 lignes de la fin du paquet : les 50 suivantes arrivent, et les valeurs des lignes entrées dans la fenêtre
        var scrolled = Assert.Single(await Batches(runtime, () => runtime.ViewportAsync("galProjets", 60, 50)));
        Assert.Equal(150, scrolled.Rows["galProjets"].Length);
        Assert.Equal(40, Labels(scrolled));
        Assert.Equal(150d, await Loaded());

        // Une écriture recharge la galerie non triée (player publié) : le chargement repart de 100 et la fenêtre au début.
        // La sélection au-delà des lignes chargées retombe sur la première ligne (relevé N10) ; dans le premier paquet, elle
        // suit l'enregistrement
        await Step(runtime, "Select(galProjets, 150)");
        await Step(runtime, "Patch('Projets pp', galProjets.Selected, {Nom: \"PAG X\"})");
        Assert.Equal(100d, await Loaded());
        Assert.Equal("PAG 001", await Selected(runtime, "galProjets"));

        await Batches(runtime, () => runtime.ViewportAsync("galProjets", 60, 50));
        Assert.Equal(150d, await Loaded());
        await Step(runtime, "Select(galProjets, 5)");
        await Step(runtime, "Patch('Projets pp', galProjets.Selected, {Nom: \"PAG Y\"})");
        Assert.Equal(100d, await Loaded());
        Assert.Equal("PAG Y", await Selected(runtime, "galProjets"));

        // Le chargement repart à 100 quand la requête change (relevé : nouvelle recherche) : galRech, filtrée sur
        // txtRech.Text ; recharger ses paquets puis effacer la recherche ramène le compteur à 100, pas à 150
        async Task<double> Count(string gallery) =>
            (await runtime.EvalAsync(null, $"CountRows({gallery}.AllItems)", false, null)).ToObject() is double n ? n : -1;
        Assert.Equal(100d, await Count("galRech"));
        await runtime.InputAsync("txtRech.Text", FormulaValue.New("P"));
        Assert.Equal(100d, await Count("galRech"));
        await Batches(runtime, () => runtime.ViewportAsync("galRech", 60, 50));
        Assert.Equal(150d, await Count("galRech"));
        await runtime.InputAsync("txtRech.Text", FormulaValue.New(""));
        Assert.Equal(100d, await Count("galRech"));
        Assert.Empty(runtime.Inconsistencies);
    }

    // Galerie sur une table ou une requête déléguée (Filter, Sort) : ses paquets de 100 sont des pages lues dans la source,
    // au-delà de la limite de lignes de données de l'app (3 ici). Une lecture non déléguée s'arrête à la limite, de la table
    // comme d'une requête ; un nombre de lignes fixé (FirstN) n'y est pas soumis
    [Fact]
    public async Task GalleryPagingBeyondRowLimit()
    {
        var runtime = Tables(250, rowLimit: 3);
        await Batches(runtime, () => runtime.StartAsync());
        async Task<double> Count(string formula) => (await runtime.EvalAsync(null, $"CountRows({formula})", false, null)).ToObject() is double n ? n : -1;

        Assert.Equal(3d, await Count("ForAll('Projets pp', Nom)"));
        Assert.Equal(3d, await Count("ForAll(Filter('Projets pp', StartsWith(Nom, \"PAG\")), Nom)"));
        Assert.Equal(10d, await Count("ForAll(FirstN('Projets pp', 10), Nom)"));
        foreach (var gallery in new[] { "galProjets", "galRech", "galTri" })
        {
            Assert.Equal(100d, await Count($"{gallery}.AllItems"));
            await Batches(runtime, () => runtime.ViewportAsync(gallery, 230, 50));
            Assert.Equal(250d, await Count($"{gallery}.AllItems"));
        }
        Assert.Equal("PAG 250", (await runtime.EvalAsync(null, "Last(galTri.AllItems).Nom", false, null)).ToObject());
        Assert.Empty(runtime.Inconsistencies);
    }

    // Galerie triée sur une table (Sort) : une écriture ou un Refresh la laisse charger ses lignes et garder son défilement
    // (pas de recharge à 100, contrairement à une galerie non triée), mais sa sélection est perdue (relevé N10 au player).
    [Fact]
    public async Task GalleryPagingSorted()
    {
        var runtime = Tables(150);
        await Batches(runtime, () => runtime.StartAsync());
        async Task<double> Loaded(string gallery) =>
            (await runtime.EvalAsync(null, $"CountRows({gallery}.AllItems)", false, null)).ToObject() is double n ? n : -1;
        // les trois paquets de galTri (triée) sont chargés en défilant jusqu'au bout
        await Batches(runtime, () => runtime.ViewportAsync("galTri", 130, 50));
        Assert.Equal(150d, await Loaded("galTri"));
        await Step(runtime, "Select(galTri, 150)");
        Assert.Equal("PAG 150", await Selected(runtime, "galTri"));
        // écriture d'une autre ligne : la galerie triée garde ses 150 lignes, mais perd sa sélection
        await Step(runtime, "Patch('Projets pp', LookUp('Projets pp', Nom = \"PAG 001\"), {Budget: 1})");
        Assert.Equal(150d, await Loaded("galTri"));
        Assert.True((await runtime.EvalAsync(null, "IsBlank(galTri.Selected.Nom)", false, null)).ToObject() is true,
            "galerie triée : sélection perdue après une écriture");
        Assert.Empty(runtime.Inconsistencies);
    }

    // Enregistrement sélectionné disparu (relevés N1 et N10 au player publié) : le sort dépend du nombre d'opérations
    // d'écriture sur la source dans la même action. Collection : Remove seul (une opération) → la ligne à la même position ;
    // ClearCollect (une opération) → la position ; Remove accompagné d'une autre écriture (deux opérations) → la première ligne.
    // Dernière ligne supprimée : collection, la nouvelle dernière.
    [Fact]
    public async Task GallerySelectionGoneCollection()
    {
        var runtime = await Started();
        async Task Seed() => await Step(runtime, "ClearCollect(colItems, ForAll(Sequence(5), {Id: Value, Nom: Char(64 + Value)}))");
        await Seed();
        await Step(runtime, "Navigate(Galeries)");
        // C (3ᵉ ligne) sélectionné, seul disparaît : la ligne à sa position devient la sélection → D
        await Step(runtime, "Select(galItems, 3)");
        Assert.Equal("C", await Selected(runtime, "galItems"));
        await Step(runtime, "Remove(colItems, LookUp(colItems, Id = 3))");
        Assert.Equal("D", await Selected(runtime, "galItems"));
        // Deux Remove seuls dans deux actions, sans lecture entre elles : chacun garde la position → C, puis D, disparus → E
        await Seed();
        await Step(runtime, "Select(galItems, 3)");
        await Step(runtime, "Remove(colItems, LookUp(colItems, Id = 3))");
        await Step(runtime, "Remove(colItems, LookUp(colItems, Id = 4))");
        Assert.Equal("E", await Selected(runtime, "galItems"));
        // C disparaît et B est renommé Z dans la même action (deux opérations) : première ligne → A
        await Seed();
        await Step(runtime, "Select(galItems, 3)");
        await Step(runtime, "Remove(colItems, LookUp(colItems, Id = 3)); Patch(colItems, LookUp(colItems, Id = 2), {Nom: \"Z\"})");
        Assert.Equal("A", await Selected(runtime, "galItems"));
        // ClearCollect avec une ligne insérée avant la sélectionnée : la sélection suit la position, pas l'identité
        await Seed();
        await Step(runtime, "Select(galItems, 2)"); // B
        await Step(runtime, "ClearCollect(colItems, ForAll(Sequence(3), {Id: Value, Nom: \"rel_\" & Text(Value)}))");
        Assert.Equal("rel_2", await Selected(runtime, "galItems"));
        // Dernière ligne supprimée : collection, la nouvelle dernière
        await Seed();
        await Step(runtime, "Select(galItems, 5)"); // E, la dernière
        await Step(runtime, "Remove(colItems, LookUp(colItems, Id = 5))");
        Assert.Equal("D", await Selected(runtime, "galItems"));
        Assert.Empty(runtime.Inconsistencies);
    }

    // Table de l'app : Remove seul du sélectionné → plus aucune sélection, où qu'il soit (milieu comme dernière ligne).
    // Remove accompagné d'une autre écriture dans la même action → première ligne.
    [Fact]
    public async Task GallerySelectionGoneTable()
    {
        var runtime = Tables(3); // PAG 001, PAG 002, PAG 003 ; galProjets non triée
        await Batches(runtime, () => runtime.StartAsync());
        // la sélection disparaît en position du milieu : table, plus aucune sélection
        await Step(runtime, "Select(galProjets, 2)");
        await Step(runtime, "Remove('Projets pp', galProjets.Selected)");
        Assert.True((await runtime.EvalAsync(null, "IsBlank(galProjets.Selected.Nom)", false, null)).ToObject() is true,
            "table, Remove seul : plus aucune sélection");
        // Remove accompagné d'une autre écriture dans la même action : première ligne (il ne reste que PAG 001)
        await Step(runtime, "Select(galProjets, 2)"); // PAG 003
        await Step(runtime, "Remove('Projets pp', galProjets.Selected); Patch('Projets pp', LookUp('Projets pp', Nom = \"PAG 001\"), {Budget: 1})");
        Assert.Equal("PAG 001", await Selected(runtime, "galProjets"));
        Assert.Empty(runtime.Inconsistencies);
    }

    // Recherche, sans écriture : la sélection filtrée hors de la liste prend la ligne à sa position, bornée ; liste vide puis
    // remplie, elle reprend
    [Fact]
    public async Task GallerySelectionSearch()
    {
        var runtime = Tables(3);
        await Batches(runtime, () => runtime.StartAsync());
        await Step(runtime, "Select(galRech, 2)");
        await runtime.InputAsync("txtRech.Text", FormulaValue.New("Z"));
        Assert.Equal("", await Selected(runtime, "galRech"));
        await runtime.InputAsync("txtRech.Text", FormulaValue.New(""));
        Assert.Equal("PAG 002", await Selected(runtime, "galRech"));
        await Step(runtime, "Select(galRech, 3)");
        await runtime.InputAsync("txtRech.Text", FormulaValue.New("PAG 001"));
        Assert.Equal("PAG 001", await Selected(runtime, "galRech"));
        Assert.Empty(runtime.Inconsistencies);
    }

    static async Task<string> Selected(Runtime runtime, string gallery) =>
        (await runtime.EvalAsync(null, gallery + ".Selected.Nom", false, null)).ToObject() as string ?? "";

    // Horloge de l'hôte (temps réel) : seules les échéances passées sont atteintes ; NextTimerEnd pour le réveil
    [Fact]
    public async Task HostClock()
    {
        double now = 0;
        var runtime = new Runtime(Fixtures.Load("Runtime")) { Clock = () => now };
        await runtime.StartAsync();
        await Step(runtime, "Navigate(Detail)");
        await Step(runtime, "Set(gDurees, true)");
        now = 100;
        await runtime.AdvanceTimersAsync();
        Assert.Equal(1100, runtime.NextTimerEnd);
        now = 600;
        await runtime.AdvanceTimersAsync();
        Assert.Equal(0d, (await runtime.EvalAsync(null, "gCourt", false, null)).ToObject());
        now = 1150;
        await runtime.AdvanceTimersAsync();
        Assert.Equal(1d, (await runtime.EvalAsync(null, "gCourt", false, null)).ToObject());
        Assert.Equal(2150, runtime.NextTimerEnd);
    }

    // SetFocus (relevé au player) : le lot porte la cible quand le contrôle peut prendre le focus — un `TabIndex`
    // publié à 0 ou plus. Sans effet, et sans erreur : sur une galerie (même portée à un `TabIndex` positif), sur un
    // libellé ou une forme (`-1` par défaut), sur un contrôle d'un autre écran, sur un contrôle de modèle hors de sa
    // ligne. La dernière cible demandée pendant l'action gagne
    [Fact]
    public async Task SetFocusChoosesItsTarget()
    {
        var runtime = await Started();
        Assert.Equal("btnAjouter", Assert.Single(await Batches(runtime, () => Step(runtime, "SetFocus(btnAjouter)"))).Focus);
        Assert.Equal("txtNom", Assert.Single(await Batches(runtime, () => Step(runtime, "SetFocus(btnAjouter); SetFocus(txtNom)"))).Focus);

        // Rien d'autre ne change : pas de lot du tout
        foreach (var formula in new[] { "SetFocus(lblTitre)", "SetFocus(rectFond)", "SetFocus(icoNom)", "SetFocus(txtDefaut)" })
            Assert.Empty(await Batches(runtime, () => Step(runtime, formula)));

        await Step(runtime, "Navigate(Galeries)");
        Assert.Empty(await Batches(runtime, () => Step(runtime, "SetFocus(galItems)")));
        Assert.Equal("txtDefaut", Assert.Single(await Batches(runtime, () => Step(runtime, "SetFocus(txtDefaut)"))).Focus);
    }

    // ScreenTransition publiée avec le nouvel écran ; Back joue l'inverse de l'aller (Fade : fondu entrant, relevé), ou la
    // transition donnée ; None : aucune
    [Theory]
    [InlineData("Fade", "Fade")]
    [InlineData("Cover", "UnCoverRight")]
    [InlineData("UnCover", "CoverRight")]
    [InlineData("None", null)]
    public async Task ScreenTransitions(string forward, string? back)
    {
        var runtime = await Started();
        var start = runtime.CurrentScreen;
        var go = Assert.Single(await Batches(runtime, () => Step(runtime, $"Navigate(Galeries, ScreenTransition.{forward})")));
        Assert.Equal(("Galeries", forward == "None" ? null : forward), (go.Screen, go.Transition));
        var ret = Assert.Single(await Batches(runtime, () => Step(runtime, "Back()")));
        Assert.Equal((start, back), (ret.Screen, ret.Transition));
        await Step(runtime, "Navigate(Galeries)");
        Assert.Equal("Cover", Assert.Single(await Batches(runtime, () => Step(runtime, "Back(ScreenTransition.Cover)"))).Transition);
    }

    // Notify : bandeau du player (relevé) — Information par défaut, 10 s ; type et délai lus ; un bandeau par appel, dans l'ordre
    [Fact]
    public async Task NotifyBanners()
    {
        var runtime = await Started();
        var batch = Assert.Single(await Batches(runtime, () => Step(runtime,
            """Notify("un"); Notify("deux", NotificationType.Error); Notify("trois", NotificationType.Success, 2000)""")));
        Assert.Equal([new Effect("notify", "un", Type: "Information", Timeout: 10000), new Effect("notify", "deux", Type: "Error", Timeout: 10000),
            new Effect("notify", "trois", Type: "Success", Timeout: 2000)], batch.Effects!);
    }

    // Launch, Copy, Download, Print : effets sur le navigateur, dans le lot de l'action et dans l'ordre. Launch ajoute ses
    // paramètres à la requête de l'adresse, encodés (doc Microsoft) ; LaunchTarget.Replace : la page même
    [Fact]
    public async Task BrowserEffects()
    {
        var runtime = await Started();
        var batch = Assert.Single(await Batches(runtime, () => Step(runtime,
            """Launch("https://a.fr/p", "q", "a b", "n", 2); Copy("texte"); Download("https://a.fr/f.pdf"); Print()""")));
        Assert.Equal([new Effect("launch", "https://a.fr/p?q=a%20b&n=2"), new Effect("copy", "texte"), new Effect("download", "https://a.fr/f.pdf"), new Effect("print")],
            batch.Effects!);
        batch = Assert.Single(await Batches(runtime, () => Step(runtime, """Launch("https://a.fr/?x=1", {y: "é"}, LaunchTarget.Replace)""")));
        Assert.Equal(new Effect("launch", "https://a.fr/?x=1&y=%C3%A9", true), Assert.Single(batch.Effects!));
        Assert.Equal("https://a.fr/?x=1&y=%C3%A9", runtime.Launches[^1]);
        // Effets propres à leur action : le lot suivant n'en porte pas
        Assert.All(await Batches(runtime, () => Step(runtime, "Navigate(Galeries)")), b => Assert.Null(b.Effects));
    }

    // SaveData, ClearData : effets save (nom et lignes) et clear (nom, null pour tout) que l'UI garde dans le navigateur ; Restore :
    // ce qu'elle a gardé, relu par LoadData au type de la collection (texte, booléen)
    [Fact]
    public async Task SavedDataKeptByTheBrowser()
    {
        var runtime = await Started();
        var batch = Assert.Single(await Batches(runtime, () => Step(runtime, """SaveData(Taches, "cache"); ClearData("x"); ClearData()""")));
        Assert.Equal(["save", "clear", "clear"], batch.Effects!.Select(e => e.Kind));
        Assert.Equal(2, batch.Effects![0].Data!.Rows.Count());
        Assert.Equal(["cache", "x", null], batch.Effects.Select(e => e.Value));
        var saved = (JsonArray)JsonValues.ToJson(batch.Effects[0].Data!, 8)!;

        var next = await Started();
        next.Restore(new Dictionary<string, Func<RecordType, List<RecordValue>>>
        {
            ["cache"] = type => [.. ((TableValue)JsonValues.FromJson(saved, type.ToTable())).Rows.Select(r => r.Value)],
        });
        await Step(next, """Clear(Taches); LoadData(Taches, "cache")""");
        Assert.Equal("Écrire|false;Relire|true", (await next.EvalAsync(null, """Concat(Taches, Nom & "|" & Fait, ";")""", false, null)).ToObject());
    }

    // Coût en évaluations de formules : un écran affiché la première fois, puis revisité (valeurs en cache), une saisie (seulement
    // ce qui en dépend). Liste : galeries imbriquées, dont chaque ligne publie aussi le modèle et VisibleIndex de la sienne
    [Fact]
    public async Task ActionCostIsLocal()
    {
        var runtime = await Started();
        async Task<int> Cost(string formula)
        {
            var before = runtime.Evaluations;
            await Step(runtime, formula);
            return runtime.Evaluations - before;
        }
        var first = await Cost("Navigate(Liste)");
        await Cost("Navigate(Accueil)");
        var again = await Cost("Navigate(Liste)");
        var input = await Cost("SetProperty(txtSous.Text, \"z\")");
        Assert.True(first < 320 && again < first / 10 && input <= 2, $"écran : {first}, revisité : {again}, saisie : {input}");
    }

    // Garde-fou : une action qui évalue sans fin est coupée par une erreur, pas par la mémoire du process
    [Fact]
    public async Task RunawayActionIsCut()
    {
        var errors = new List<string>();
        var runtime = new Runtime(Fixtures.Load("Runtime")) { MaxEvaluations = 10 };
        runtime.OnUpdate = batch => errors.AddRange(batch.Props.Where(p => p.Value is ErrorValue).Select(p => Runtime.Errors((ErrorValue)p.Value)));
        if (await runtime.StartAsync() is { } error) errors.Add(error);
        Assert.Contains(errors, e => e.Contains("trop d'évaluations"));
    }
}
