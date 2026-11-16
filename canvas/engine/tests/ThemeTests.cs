// Thèmes modernes : la rampe de marque que le moteur déduit de References/ModernThemes.json (Typing/BrandPalette, port du
// Theme Designer de Fluent UI v9), et ce qu'en publie le moteur. Les teintes attendues sont relevées au player et dans
// Studio (docs/fr/support.md) : Orange et Bleu marin (torsion et dynamisme à 0), unLocked et Locked (torsion 59, dynamisme
// −47, verrou ou pas sur la même clé), la série powerappsred (dont torsion 91 et dynamisme −71, et une teinte retouchée à
// la main), RedTheme (thème prédéfini du produit, que l'archive ne décrit que par son nom, rampe relevée au player).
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

    // Le texte sur Primary : noir si la luminosité YIQ atteint 128, blanc sinon (relevé : frontière entre 7f7f7f et 808080 ;
    // 767676, 777777 et 00a000 en blanc excluent un seuil de contraste WCAG ; 00e000 et 4040ff excluent la luminosité HSL)
    [Theory]
    [InlineData("757575", "ffffff")]
    [InlineData("767676", "ffffff")]
    [InlineData("777777", "ffffff")]
    [InlineData("7f7f7f", "ffffff")]
    [InlineData("808080", "000000")]
    [InlineData("00a000", "ffffff")]
    [InlineData("00e000", "000000")]
    [InlineData("4040ff", "ffffff")]
    [InlineData("796618", "ffffff")]
    [InlineData("3ec0c9", "000000")]
    [InlineData("6a7a7f", "ffffff")]
    [InlineData("0f6cbd", "ffffff")]
    public void TexteSurPrimary(string primary, string expected) => Assert.Equal(expected, BrandPalette.Foreground(primary));

    // Thèmes personnalisés à couleur principale verrouillée, relevés au player : rampe (mélange sRGB par pas de 10 %) et texte
    [Theory]
    [InlineData("808080", "262626 333333 404040 4d4d4d 5a5a5a 666666 737373 808080 8d8d8d 999999 a6a6a6 b3b3b3 c0c0c0 cccccc d9d9d9 e6e6e6 000000")]
    [InlineData("767676", "232323 2f2f2f 3b3b3b 474747 535353 5e5e5e 6a6a6a 767676 848484 919191 9f9f9f adadad bbbbbb c8c8c8 d6d6d6 e4e4e4 ffffff")]
    [InlineData("757575", "232323 2f2f2f 3b3b3b 464646 525252 5e5e5e 696969 757575 838383 919191 9e9e9e acacac bababa c8c8c8 d6d6d6 e3e3e3 ffffff")]
    [InlineData("777777", "242424 303030 3c3c3c 474747 535353 5f5f5f 6b6b6b 777777 858585 929292 a0a0a0 adadad bbbbbb c9c9c9 d6d6d6 e4e4e4 ffffff")]
    [InlineData("7f7f7f", "262626 333333 404040 4c4c4c 595959 666666 727272 7f7f7f 8c8c8c 999999 a5a5a5 b2b2b2 bfbfbf cccccc d9d9d9 e5e5e5 ffffff")]
    [InlineData("00a000", "003000 004000 005000 006000 007000 008000 009000 00a000 1aaa1a 33b333 4dbd4d 66c666 80d080 99d999 b3e3b3 cceccc ffffff")]
    [InlineData("00e000", "004300 005a00 007000 008600 009d00 00b300 00ca00 00e000 1ae31a 33e633 4de94d 66ec66 80f080 99f399 b3f6b3 ccf9cc 000000")]
    [InlineData("4040ff", "13134d 1a1a66 202080 262699 2d2db3 3333cc 3a3ae6 4040ff 5353ff 6666ff 7979ff 8c8cff a0a0ff b3b3ff c6c6ff d9d9ff ffffff")]
    public void RampeVerrouillée(string key, string expected)
    {
        var ramp = BrandPalette.Locked("#" + key);
        Assert.Equal(expected.Split(' '), ramp.Append(BrandPalette.Foreground(ramp[7])).ToArray());
    }

    // Rampe calculée d'une clé très claire (OrLibre : ffd700, torsion et dynamisme 0, non verrouillé) : Primary recalé à 796618
    [Fact]
    public void RampeCalculéeCléClaire() => Assert.Equal(
        "040301 1d190a 302911 3d3413 4c4015 5b4d16 6a5917 796618 897418 998118 aa8f17 bb9d15 ccac13 ddba0f efc908 ffd929".Split(' '),
        BrandPalette.Brand("#ffd700", 0, 0));

    // Thèmes prédéfinis du produit : l'archive ne porte que leur nom, la rampe est la table relevée au player ; texte blanc
    [Theory]
    [InlineData("TeamsTheme", "2b2b40 2f2f4a 333357 383966 3d3e78 444791 4f52b2 5b5fc7 7579eb 7f85f5 9299f7 aab1fa b6bcfa c5cbfa dce0fa e8ebfa")]
    [InlineData("SharePointTheme", "091e1f 0b2829 0d3133 0e3d40 0f4b4f 0f575c 0e656b 0c757d 17878f 2799a1 3babb2 55b9c2 74ccd4 94dae0 b6eaf0 d7f2f5")]
    [InlineData("SteelTheme", "000000 0a1518 0e232a 0d323d 094150 005164 0f6176 287086 3e8095 5390a4 68a0b3 7eb0c2 96c0d0 aed0dd c8e0e9 e3f0f5")]
    [InlineData("RedTheme", "000000 200f0b 361613 4f1d1a 692220 842826 a02c2c bd3133 d73a3c e94f4c f8665e ff8176 ff9d92 ffb8ae ffd0ca ffe8e5")]
    [InlineData("OrangeTheme", "270f02 311302 441b03 5c2504 7c3003 a04008 ba4a08 e05606 f0620f f77426 f98845 faa06b fbbf9d fdcfb4 fee5d7 ffefe4")]
    [InlineData("GreenTheme", "092108 12250d 123410 113d0f 164412 154412 196b14 2d8028 34982f 48a33e 51ae4c 66b962 83c87d a6d799 c2e5b9 e0f3db")]
    [InlineData("PlatinumTheme", "121414 1e2122 292e30 353d3f 424b4e 4f5a5e 5c6a6e 6a7a7f 7a8a8f 8b9a9f 9cabaf afbbbf c2cccf d6dde0 eaeef0 f3f5f6")]
    public void ThèmePrédéfini(string name, string expected)
    {
        var ramp = BrandPalette.Ramp(new ModernTheme(name));
        Assert.Equal(expected.Split(' '), ramp);
        Assert.Equal("ffffff", BrandPalette.Foreground(ramp[7]));
    }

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

    // RedTheme de l'archive (décrit par son seul nom) prend la rampe relevée du produit ; un nom inconnu, la statique de Fluent
    [Fact]
    public void ThèmeSansClé()
    {
        Assert.Equal(BrandPalette.Predefined["RedTheme"], BrandPalette.Ramp(Theme("RedTheme")));
        Assert.Equal(BrandPalette.Default, BrandPalette.Ramp(new ModernTheme("Inconnu")));
    }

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
        // Thème prédéfini que l'archive ne décrit que par son nom : la rampe relevée du produit
        Assert.Equal("#bd3133ff", Json(await runtime.EvalAsync(null, "RedTheme.Colors.Primary", true, null)));
        Assert.Equal("#000000ff", Json(await runtime.EvalAsync(null, "RedTheme.Colors.Darker70", true, null)));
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
