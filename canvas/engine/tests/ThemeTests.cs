// Thèmes modernes : la rampe de marque que le moteur déduit de References/ModernThemes.json (Typing/BrandPalette, port du
// Theme Designer de Fluent UI v9), et ce qu'en publie le moteur. Les teintes attendues sont relevées au player et dans
// Studio (docs/support.md) : Orange et Bleu marin (torsion et dynamisme à 0), unLocked et Locked (torsion 59, dynamisme
// −47, verrou ou pas sur la même clé), la série powerappsred (dont torsion 91 et dynamisme −71, et une teinte retouchée à
// la main), RedTheme (thème prédéfini du produit, que l'archive ne décrit que par son nom).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class ThemeTests
{
    static ModernTheme Theme(string name) => Fixtures.Load("Themes").Data.Themes.Single(t => t.Name == name);

    [Theory]
    // La rampe de marque : le calcul de Fluent, échantillonné à linearity = 1 et dynamisme aux deux points de contrôle,
    // rend exactement les valeurs du player (teintes HSL 21 pour Orange, 217 pour Bleu marin)
    [InlineData("Orange", "060200,241307,3c1d0c,50240f,652c10,7b3411,913b11,a84310,bf4b0f,d7530e,eb6019,f2773b,f88d58,fda275,ffb794,ffccb4")]
    [InlineData("Bleu marin", "020207,0f162a,0e244d,173060,293c6a,394875,48557f,57628a,677094,767d9f,858caa,959ab5,a4a9c0,b4b8cb,c4c7d6,d4d6e1")]
    // Torsion et dynamisme négatif (teinte HSL 184) : l'hélice tourne et la luminance cesse d'être monotone le long de la
    // courbe. La marche visible entre 140 et 150 est celle du calcul de Fluent : le player la rend aussi
    [InlineData("unLocked", "020403,151a18,202c28,273834,2f4640,37534e,3e615c,45706b,4c7f7b,538e8c,5a9d9e,60adb0,66bdc4,69ced8,a8d5dc,c4e2e8")]
    // Couleur principale verrouillée, même clé : Primary est la clé et les autres teintes la clé mélangée à noir et blanc
    // par pas de 10 % ; torsion et dynamisme ignorés. Verrouillé et non verrouillé ne donnent donc pas la même rampe
    [InlineData("Locked", "133a3c,194d50,1f6065,257379,2b868d,329aa1,38adb5,3ec0c9,51c6ce,65cdd4,78d3d9,8bd9df,9fe0e4,b2e6e9,c5ecef,d8f2f4")]
    [InlineData("PowerAppsTheme", "061724,082338,0a2e4a,0c3b5e,0e4775,0f548c,115ea3,0f6cbd,2886de,479ef5,62abf5,77b7f7,96c6fa,b4d6fa,cfe4fa,ebf3fc")]
    // Une teinte retouchée à la main (ColorOverrides, case 9 = indice 100 = Lighter20) remplace celle du calcul, verrou ou
    // pas. Le reste de la rampe suit le calcul, y compris aux réglages extrêmes de Studio (91 et −71)
    [InlineData("powerappsred-locked-modified", "390f0f,4c1414,5f191a,711d1f,842224,972729,aa2c2e,bd3133,c44647,1b55d1,d16f70,d78385,de9899,e5adad,ebc1c2,f2d6d6")]
    [InlineData("powerappsred-unlocked-modified_1", "060201,25110d,3f1916,551e1b,6c2320,842726,9c2c2b,b53031,c4423f,1b55d1,d66d63,de8076,e5948a,eba79e,f1bab2,f6cdc7")]
    [InlineData("powerappsred-unlocked-modified-torsion-variance", "050203,201317,371e24,4a262d,5e2e34,73363b,883f40,9d4944,b35245,1b55d1,b97e69,c19079,c9a18a,d1b29d,dac3b1,e3d4c6")]
    public void Rampe(string name, string expected) => Assert.Equal(expected.Split(','), BrandPalette.Ramp(Theme(name)));

    // Le texte sur Primary : celui de blanc ou noir qui contraste le plus. Relevé : noir sur #3ec0c9 (Locked), blanc sur
    // les autres (#0f6cbd, #a84310, #57628a, #45706b, #bd3133)
    [Theory]
    [InlineData("Locked", "000000")]
    [InlineData("unLocked", "ffffff")]
    [InlineData("Orange", "ffffff")]
    [InlineData("Bleu marin", "ffffff")]
    [InlineData("PowerAppsTheme", "ffffff")]
    [InlineData("powerappsred-locked-modified", "ffffff")]
    public void TexteSurPrimary(string name, string expected) => Assert.Equal(expected, BrandPalette.Foreground(BrandPalette.Ramp(Theme(name))[7]));

    // Ce que l'archive porte pour chaque thème : clé, torsion, dynamisme, verrou, police (liste CSS) et overrides. Une
    // entrée sans clé est un thème que l'archive ne décrit pas (PowerAppsTheme, RedTheme) ; une case vide d'override vaut
    // « teinte calculée »
    [Fact]
    public void ThemesDeLArchive()
    {
        Assert.Equal(["PowerAppsTheme", "Bleu marin", "Orange", "powerappsred-locked-modified", "RedTheme",
            "powerappsred-unlocked-modified_1", "powerappsred-unlocked-modified-torsion-variance",
            "powerappsred-locked-modified-torsion-variance", "unLocked", "Locked"], Fixtures.Load("Themes").Data.Themes.Select(t => t.Name));
        var red = Theme("powerappsred-unlocked-modified-torsion-variance");
        Assert.Equal(("#bd3133", 91d, -71d, false), (red.Key, red.HueTorsion, red.Vibrancy, red.PrimaryLocked));
        Assert.Equal("Arial, sans-serif", red.Font);
        // 16 cases alignées sur les indices, vides sauf celle retouchée (indice 100), hex ramené à « rrggbb »
        Assert.Equal("1b55d1", red.Overrides![9]);
        Assert.Equal(15, red.Overrides!.Count(o => o == null));
        Assert.Null(Theme("RedTheme").Key);
        Assert.Null(Theme("Orange").Overrides);
    }

    // Un thème que l'archive ne décrit que par son nom : le moteur n'a pas sa rampe. PowerAppsTheme vaut celle de Fluent
    // (rampe statique relevée au player) ; un thème prédéfini du produit comme RedTheme tombe sur la même, à défaut
    [Fact]
    public void ThemePredéfiniSansDonnées() => Assert.Equal(BrandPalette.Default, BrandPalette.Ramp(Theme("RedTheme")));

    // Les teintes retouchées d'un thème sans clé ne touchent pas la rampe statique partagée
    [Fact]
    public void OverridesSansCléLaissentLaRampeStatique()
    {
        var before = BrandPalette.Default.ToArray();
        var ramp = BrandPalette.Ramp(new ModernTheme("Perso", Overrides: ["ff0000"]));
        Assert.Equal("ff0000", ramp[0]);
        Assert.Equal(before, BrandPalette.Default);
    }

    // App.Theme : le thème actif, désigné par la règle Theme de Src/App.pa.yaml (=Orange ici). Ses valeurs sortent par
    // les formules de l'app et par les défauts du catalogue qui citent App.Theme (Rectangle.Fill = App.Theme.Colors.Primary,
    // Classic/Button Color = …PrimaryForeground) : rien de nouveau sur le fil, le front ne voit que des valeurs plates
    [Fact]
    public async Task ThemeActifPublie()
    {
        Publication? start = null;
        var runtime = new Runtime(Fixtures.Load("Themes"));
        runtime.OnUpdate = batch => start = batch;
        await runtime.StartAsync();
        var props = start!.Props;
        Assert.Equal("Orange", ((StringValue)props["lblTheme.Text"]).Value);
        Assert.Equal("#a84310ff", Json(props["rectPrimaire.Fill"]));
        Assert.Equal("#ffffffff", Json(props["btnPrimaire.Color"]));
        // La police : App.Theme.Font est le texte de la liste CSS de l'archive, et la propriété Font des contrôles
        // classiques vaut ce texte par défaut (Studio y écrit la règle App.Theme.Font dans le publié) — le front a une
        // famille CSS applicable telle quelle
        Assert.Equal("'Segoe UI', 'Open Sans', sans-serif", ((StringValue)props["btnPrimaire.Font"]).Value);
        // Une famille du menu (valeur d'énumération) dans cette propriété de texte : son libellé, pas la liste du thème
        Assert.Equal("Open Sans", ((StringValue)props["lblPolice.Font"]).Value);
    }

    // Chaque thème de l'archive est aussi un global typé en record, lu par les formules comme App.Theme
    [Fact]
    public async Task ThemesGlobaux()
    {
        var runtime = new Runtime(Fixtures.Load("Themes"));
        Assert.Equal("#3ec0c9ff", Json(await runtime.EvalAsync(null, "Locked.Colors.Primary", true, null)));
        Assert.Equal("#45706bff", Json(await runtime.EvalAsync(null, "unLocked.Colors.Primary", true, null)));
        Assert.Equal("#000000ff", Json(await runtime.EvalAsync(null, "Locked.Colors.PrimaryForeground", true, null)));
        Assert.Equal("#0f6cbdff", Json(await runtime.EvalAsync(null, "PowerAppsTheme.Colors.Primary", true, null)));
        // La teinte retouchée à la main arrive dans les formules comme les autres
        Assert.Equal("#1b55d1ff", Json(await runtime.EvalAsync(null, "'powerappsred-locked-modified'.Colors.Lighter20", true, null)));
        // Un nom d'appellation courante (« Bleu marin ») s'écrit entre apostrophes dans une formule, comme dans l'app réelle
        Assert.Equal("Bleu marin", ((StringValue)await runtime.EvalAsync(null, "'Bleu marin'.Name", true, null)).Value);
        Assert.Equal("#0e244dff", Json(await runtime.EvalAsync(null, "'Bleu marin'.Colors.Darker50", true, null)));
    }

    // Changer le thème change beaucoup de valeurs publiées : les défauts qui citent App.Theme suivent la nouvelle rampe
    [Fact]
    public async Task ChangerDeThemeRepublie()
    {
        var app = Fixtures.Load("Themes");
        var runtime = new Runtime(app);
        await runtime.StartAsync();
        Assert.Equal("#a84310ff", Json(await runtime.EvalAsync(null, "App.Theme.Colors.Primary", true, null)));
        // La même app avec un thème actif différent : Locked, verrouillé sur sa clé
        var locked = app with { Elements = [.. app.Elements.Select(e => e.Name == "App"
            ? e with { Formulas = e.Formulas.ToDictionary(f => f.Key, f => f.Key == "Theme" ? new Formula("Locked", false) : f.Value) }
            : e)] };
        var autre = new Runtime(locked);
        Assert.Equal("#3ec0c9ff", Json(await autre.EvalAsync(null, "App.Theme.Colors.Primary", true, null)));
        Assert.Equal("#133a3cff", Json(await autre.EvalAsync(null, "App.Theme.Colors.Darker70", true, null)));
    }

    // Valeur publiée telle que le fil l'envoie (couleur en « #rrggbbaa », énumération en libellé)
    static string Json(FormulaValue value) => Hosting.JsonValues.ToJson(value)!.GetValue<string>();
}
