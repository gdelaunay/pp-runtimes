// Runtime de dev (Hosting/DevServer et DevSession) : messages de l'UI traités un à un, un message par événement avec ce qui a
// changé, et médias de l'app servis par GET /media/<nom>
using System.Text.Json.Nodes;
using System.Threading.Channels;
using PpCanvas.Execution;
using PpCanvas.Hosting;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class DevSessionTests
{
    // Session sur une app de test ; messages envoyés à l'UI
    sealed class Ui : IAsyncDisposable
    {
        readonly Channel<JsonObject> _sent = Channel.CreateUnbounded<JsonObject>();
        readonly CancellationTokenSource _stop = new();
        Task? _running;

        public DevSession Session { get; }

        public Ui(string app = "Runtime", RunContext? context = null) : this(new AppTypes(Fixtures.Load(app)), context) { }

        public Ui(AppTypes types, RunContext? context = null) => Session = new DevSession(types, context ?? RunContext.Empty, text =>
        {
            _sent.Writer.TryWrite((JsonObject)JsonNode.Parse(text)!);
            return Task.CompletedTask;
        });

        // Démarrage : la session attend les données de SaveData gardées par le navigateur, premier message de l'UI
        public void Start(string storage = "{}")
        {
            _running = Session.RunAsync(_stop.Token);
            Session.Receive($$"""{"storage": {{storage}}}""");
        }

        // Prochain message, hors {busy: true}
        public async Task<JsonObject> NextAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (true)
            {
                var message = await _sent.Reader.ReadAsync(timeout.Token);
                if (message["ack"] != null || message.ContainsKey("ack")) return message;
            }
        }

        // Prochaine question de Confirm
        public async Task<JsonObject> QuestionAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (true)
                if ((await _sent.Reader.ReadAsync(timeout.Token))["confirm"] is JsonObject question) return question;
        }

        public async ValueTask DisposeAsync()
        {
            _stop.Cancel();
            try { await (_running ?? Task.CompletedTask); }
            catch (OperationCanceledException) { }
        }
    }

    // Confirm : la question part pendant l'action, qui attend la réponse (hors file) ; la réponse est la valeur de Confirm
    [Theory]
    [InlineData(true, "confirmé")]
    [InlineData(false, "non confirmé")]
    public async Task Confirm(bool value, string text)
    {
        await using var ui = new Ui();
        ui.Start();
        await ui.NextAsync();
        ui.Session.Receive("""{"seq": 1, "select": "btnConfirmer"}""");
        var question = await ui.QuestionAsync();
        Assert.Equal("Supprimer la tâche ?", question["message"]!.GetValue<string>());
        Assert.Equal("Suppression", question["title"]!.GetValue<string>());
        Assert.Equal("Supprimer", question["confirmButton"]!.GetValue<string>());
        Assert.Null(question["cancelButton"]);
        ui.Session.Receive($$"""{"confirmed": {{question["id"]}}, "value": {{(value ? "true" : "false")}}}""");
        var done = await ui.NextAsync();
        Assert.Equal(1, done["ack"]!.GetValue<long>());
        Assert.Equal(text, done["props"]!["btnConfirmer.Text"]!.GetValue<string>());
    }

    // Démarrage : tout l'écran ; puis saisie, clic : ack et ce qui a changé ; cible inconnue : erreur
    [Fact]
    public async Task StartThenEvents()
    {
        await using var ui = new Ui();
        ui.Start();
        var start = await ui.NextAsync();
        Assert.Equal(0, start["ack"]!.GetValue<long>());
        Assert.Equal("Accueil", start["screen"]!["name"]!.GetValue<string>());
        Assert.Contains(start["screen"]!["elements"]!.AsArray(), e => e!["name"]!.GetValue<string>() == "lblTitre");
        Assert.Equal("Nouvelle", start["props"]!["txtNom.Text"]!.GetValue<string>());
        // L'écran de démarrage joue `SetFocus(txtNom)` : la cible arrive avec le lot
        Assert.Equal("txtNom", start["focus"]!.GetValue<string>());

        ui.Session.Receive("""{"seq": 1, "input": "txtNom.Text", "value": "Alpha"}""");
        var input = await ui.NextAsync();
        Assert.Equal(1, input["ack"]!.GetValue<long>());
        Assert.Equal("Alpha", input["props"]!["txtNom.Text"]!.GetValue<string>());

        ui.Session.Receive("""{"seq": 2, "select": "btnAjouter"}""");
        var click = await ui.NextAsync();
        Assert.Equal(2, click["ack"]!.GetValue<long>());
        Assert.Equal("Tâches (3) — Ana — 1", click["props"]!["lblTitre.Text"]!.GetValue<string>());

        ui.Session.Receive("""{"seq": 3, "select": "inconnu"}""");
        var unknown = await ui.NextAsync();
        Assert.Equal("inconnu : cible inconnue", unknown["error"]!.GetValue<string>());
        Assert.Null(unknown["props"]);
    }

    // Panneau des écrans : la liste part avec l'app ; navigate ouvre l'écran, un nom qui n'est pas un écran est refusé
    [Fact]
    public async Task NavigateFromScreensPanel()
    {
        await using var ui = new Ui();
        ui.Start();
        var start = await ui.NextAsync();
        Assert.Equal(["Accueil", "Detail", "Liste", "Galeries", "Formes", "Modernes", "Capteurs", "Documents", "Graphiques"],
            start["app"]!["screens"]!.AsArray().Select(s => s!.GetValue<string>()));
        ui.Session.Receive("""{"seq": 1, "navigate": "Capteurs"}""");
        Assert.Equal("Capteurs", (await ui.NextAsync())["screen"]!["name"]!.GetValue<string>());
        ui.Session.Receive("""{"seq": 2, "navigate": "txtNom"}""");
        Assert.Equal("txtNom : pas un écran", (await ui.NextAsync())["error"]!.GetValue<string>());
    }

    // Deux onglets sur la même app : types partagés, états séparés
    [Fact]
    public async Task SessionsShareTypesNotState()
    {
        var types = new AppTypes(Fixtures.Load("Runtime"));
        await using var first = new Ui(types);
        await using var second = new Ui(types);
        first.Start();
        second.Start();
        await first.NextAsync();
        await second.NextAsync();

        first.Session.Receive("""{"seq": 1, "input": "txtNom.Text", "value": "Alpha"}""");
        Assert.Equal("Alpha", (await first.NextAsync())["props"]!["txtNom.Text"]!.GetValue<string>());
        second.Session.Receive("""{"seq": 1, "select": "btnAjouter"}""");
        Assert.Equal("Tâches (3) — Ana — 1", (await second.NextAsync())["props"]!["lblTitre.Text"]!.GetValue<string>());
        first.Session.Receive("""{"seq": 2, "select": "btnAjouter"}""");
        Assert.Equal("Tâches (3) — Ana — 1", (await first.NextAsync())["props"]!["lblTitre.Text"]!.GetValue<string>());
    }

    // Layout : le message de démarrage porte les réglages de l'app, et les dimensions publiées en viennent ; en Fixe, une taille
    // rapportée est ack sans rien publier
    [Fact]
    public async Task AppLayoutAtStart()
    {
        await using var ui = new Ui();
        ui.Start();
        var start = await ui.NextAsync();
        Assert.Equal("Fixed", start["app"]!["mode"]!.GetValue<string>());
        Assert.Equal(640d, start["app"]!["width"]!.GetValue<double>());
        Assert.Equal(1136d, start["app"]!["height"]!.GetValue<double>());
        Assert.True(start["app"]!["maintainAspectRatio"]!.GetValue<bool>());
        Assert.Equal(640d, start["props"]!["App.Width"]!.GetValue<double>());
        Assert.Equal(640d, start["props"]!["Accueil.Width"]!.GetValue<double>());
        // Taille et orientation de l'écran, publiées comme les autres valeurs (enum : son nom)
        Assert.Equal(3d, start["props"]!["Accueil.Size"]!.GetValue<double>());
        Assert.Equal("Vertical", start["props"]!["Accueil.Orientation"]!.GetValue<string>());

        ui.Session.Receive("""{"seq": 1, "resize": {"width": 1000, "height": 700}}""");
        var ignored = await ui.NextAsync();
        Assert.Equal(1, ignored["ack"]!.GetValue<long>());
        Assert.False(ignored.ContainsKey("props"));

        // Taille incomplète : refusée, pas lue comme 0
        ui.Session.Receive("""{"seq": 2, "resize": {"width": 1000}}""");
        Assert.Equal("message inconnu", (await ui.NextAsync())["error"]!.GetValue<string>());
    }

    // Thème moderne de l'app : son record complet arrive dans le champ `theme` du message de démarrage — les teintes ne
    // passent dans `props` que par les formules des contrôles qui les citent
    [Theory]
    [InlineData("Runtime", "PowerAppsTheme", "#0f6cbdff")]
    [InlineData("Themes", "Orange", "#a84310ff")]
    public async Task ThemeAtStart(string app, string name, string primary)
    {
        await using var ui = new Ui(app);
        ui.Start();
        var start = await ui.NextAsync();
        Assert.Equal(name, start["theme"]!["Name"]!.GetValue<string>());
        Assert.Equal(primary, start["theme"]!["Colors"]!["Primary"]!.GetValue<string>());
        // Le texte sur Primary, calculé par le moteur selon le contraste (les deux thèmes sont sombres : blanc)
        Assert.Equal("#ffffffff", start["theme"]!["Colors"]!["PrimaryForeground"]!.GetValue<string>());
        // La police : la liste CSS du thème, applicable telle quelle
        Assert.StartsWith("'Segoe UI'", start["theme"]!["Font"]!.GetValue<string>());
    }

    // Le thème n'est pas répété dans un message où il n'a pas changé
    [Fact]
    public async Task ThemeOnlyWhenItChanges()
    {
        await using var ui = new Ui();
        ui.Start();
        Assert.NotNull((await ui.NextAsync())["theme"]);
        ui.Session.Receive("""{"seq": 1, "select": "btnAjouter"}""");
        Assert.False((await ui.NextAsync()).ContainsKey("theme"));
    }

    // Image d'un média de l'app : le message de démarrage porte l'URL que l'hôte lui donne (l'id de l'app ouverte y
    // tient sa place : plusieurs apps peuvent être servies par le même processus)
    [Fact]
    public async Task MediaUrlAtStart()
    {
        await using var ui = new Ui(context: RunContext.Empty with { MediaUrl = name => DevServer.MediaUrl(5180, "abc123", name) });
        ui.Start();
        var start = await ui.NextAsync();
        Assert.Equal("http://localhost:5180/media/abc123/logo", start["props"]!["imgLogo.Image"]!.GetValue<string>());
        // Nom encodé dans l'URL (espace, accent)
        Assert.Equal("http://localhost:5180/media/abc123/Mon%20Logo%20%C3%A9t%C3%A9", start["props"]!["imgAccent.Image"]!.GetValue<string>());
        // Une URL qui n'est pas un média de l'app passe telle quelle
        Assert.Equal("https://example.com/logo.png", start["props"]!["imgSite.Image"]!.GetValue<string>());
    }

    // Médias : GET /media/<nom> sert les octets de l'archive avec leur type de contenu, par nom exact (sensible à la casse comme
    // les formules) ; un nom inconnu, ou un média sans fichier (SampleImage), n'a rien
    [Fact]
    public void MediaServed()
    {
        var app = Fixtures.Load("Runtime");
        var logo = DevServer.Find(app, "logo");
        Assert.Equal("image/png", logo?.ContentType);
        Assert.Equal(app.Media.Single(m => m.Name == "logo").Content, logo?.Content);
        Assert.Null(DevServer.Find(app, "LOGO"));
        Assert.Null(DevServer.Find(app, "SampleImage"));
        Assert.NotNull(DevServer.Find(app, "Mon Logo été"));
        Assert.Null(DevServer.Find(app, "absent"));
    }

    // Frappes en attente de la même cible : seule la dernière est jouée
    [Fact]
    public async Task InputsMerge()
    {
        await using var ui = new Ui();
        foreach (var (seq, text) in new[] { (1, "A"), (2, "Al"), (3, "Alp") })
            ui.Session.Receive($$"""{"seq": {{seq}}, "input": "txtNom.Text", "value": "{{text}}"}""");
        ui.Start();
        await ui.NextAsync();
        var merged = await ui.NextAsync();
        Assert.Equal(3, merged["ack"]!.GetValue<long>());
        Assert.Equal("Alp", merged["props"]!["txtNom.Text"]!.GetValue<string>());
    }

    // Tailles en attente : seul le dernier resize est joué, la dernière taille l'emporte
    [Fact]
    public async Task ResizesMerge()
    {
        await using var ui = new Ui("Reactive");
        foreach (var (seq, width, height) in new[] { (1, 800, 600), (2, 900, 650), (3, 1000, 700) })
            ui.Session.Receive($$"""{"resize": {"width": {{width}}, "height": {{height}}}, "seq": {{seq}}}""");
        ui.Start();
        await ui.NextAsync();
        var merged = await ui.NextAsync();
        Assert.Equal(3, merged["ack"]!.GetValue<long>());
        Assert.Equal(1000d, merged["props"]!["App.Width"]!.GetValue<double>());
        Assert.Equal(700d, merged["props"]!["Ecran.Height"]!.GetValue<double>());
    }

    // Hauteurs rendues en attente : réunies en un message, la dernière par cible l'emporte
    [Fact]
    public async Task HeightsMerge()
    {
        await using var ui = new Ui("Galeries");
        ui.Session.Receive("""{"seq": 1, "heights": {"lblAuto": 30}}""");
        ui.Session.Receive("""{"seq": 2, "heights": {"lblAuto": 51.6}}""");
        ui.Start();
        await ui.NextAsync();
        var merged = await ui.NextAsync();
        Assert.Equal(2, merged["ack"]!.GetValue<long>());
        Assert.Equal(52d, merged["props"]!["lblAuto.Height"]!.GetValue<double>());
        Assert.Equal(52d, merged["props"]!["lblSuite.Y"]!.GetValue<double>());
    }

    // Arbre : la variante du YAML part avec l'élément (le front en déduit la hauteur flexible d'une galerie) ; sans variante,
    // pas de champ
    [Fact]
    public async Task ScreenTreeVariant()
    {
        await using var ui = new Ui("Galeries");
        ui.Start();
        var start = await ui.NextAsync();
        var elements = start["screen"]!["elements"]!.AsArray();
        var gallery = elements.First(e => e!["name"]!.GetValue<string>() == "galF")!;
        Assert.Equal("BrowseLayout_Flexible_SocialFeed_ver5.0", gallery["variant"]!.GetValue<string>());
        var label = elements.First(e => e!["name"]!.GetValue<string>() == "lblA")!;
        Assert.Null(label["variant"]);
    }
}
