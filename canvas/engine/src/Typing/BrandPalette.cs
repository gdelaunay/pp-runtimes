// Rampe de marque d'un thème moderne : les 16 teintes que Power Apps déduit de la couleur clé, de la torsion et du
// dynamisme qu'Studio écrit dans References/ModernThemes.json. Port fidèle du calcul du Theme Designer de Fluent UI v9
// (packages/react-components/theme-designer/src/{colors,utils} de microsoft/fluentui), en Lab D50 selon CSS Color 4.
// Le relevé au player donne les mêmes valeurs teinte par teinte, torsion et dynamisme négatifs compris — y compris les
// écarts du calcul de Fluent (marche visible entre 140 et 150 à une vibrance négative, docs/fr/support.md) :
// la parité demande de les reproduire, pas de les corriger.
//
// Chemin porté : getBrandTokensFromPalette → hexColorsFromPalette (échantillons réguliers en t le long de la courbe).
// La recherche par longueur d'arc (getPointOnCurvePath) sert à l'UI du Designer, pas à la rampe : non portée.
// reference/hue-snapping.json : hueToSnappingPointsMap de colors/hueMap.ts (360 triplets, table générée par Fluent).
using System.Globalization;
using System.Text.Json;
using PpCanvas.Model;

namespace PpCanvas.Typing;

static class BrandPalette
{
    // PowerAppsTheme : l'archive n'en porte ni clé ni réglages, la rampe est la statique de Fluent (brandWeb), relevée au player
    public static readonly string[] Default =
    [
        "061724", "082338", "0a2e4a", "0c3b5e", "0e4775", "0f548c", "115ea3", "0f6cbd",
        "2886de", "479ef5", "62abf5", "77b7f7", "96c6fa", "b4d6fa", "cfe4fa", "ebf3fc",
    ];

    // Thèmes prédéfinis du produit : l'archive ne porte que leur nom ; rampes relevées au player (Copy(JSON(App.Theme))).
    // Ce sont des tables, pas un calcul : GreenTheme n'est pas monotone (Darker30 plus clair que Darker20).
    public static readonly IReadOnlyDictionary<string, string[]> Predefined = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["PowerAppsTheme"] = Default,
        ["TeamsTheme"] = Split("2b2b40 2f2f4a 333357 383966 3d3e78 444791 4f52b2 5b5fc7 7579eb 7f85f5 9299f7 aab1fa b6bcfa c5cbfa dce0fa e8ebfa"),
        ["SharePointTheme"] = Split("091e1f 0b2829 0d3133 0e3d40 0f4b4f 0f575c 0e656b 0c757d 17878f 2799a1 3babb2 55b9c2 74ccd4 94dae0 b6eaf0 d7f2f5"),
        ["SteelTheme"] = Split("000000 0a1518 0e232a 0d323d 094150 005164 0f6176 287086 3e8095 5390a4 68a0b3 7eb0c2 96c0d0 aed0dd c8e0e9 e3f0f5"),
        ["RedTheme"] = Split("000000 200f0b 361613 4f1d1a 692220 842826 a02c2c bd3133 d73a3c e94f4c f8665e ff8176 ff9d92 ffb8ae ffd0ca ffe8e5"),
        ["OrangeTheme"] = Split("270f02 311302 441b03 5c2504 7c3003 a04008 ba4a08 e05606 f0620f f77426 f98845 faa06b fbbf9d fdcfb4 fee5d7 ffefe4"),
        ["GreenTheme"] = Split("092108 12250d 123410 113d0f 164412 154412 196b14 2d8028 34982f 48a33e 51ae4c 66b962 83c87d a6d799 c2e5b9 e0f3db"),
        ["PlatinumTheme"] = Split("121414 1e2122 292e30 353d3f 424b4e 4f5a5e 5c6a6e 6a7a7f 7a8a8f 8b9a9f 9cabaf afbbbf c2cccf d6dde0 eaeef0 f3f5f6"),
    };

    static string[] Split(string ramp) => ramp.Split(' ');

    // Les 16 teintes d'un thème : la rampe calculée depuis sa clé ; sans clé, celle du thème prédéfini de ce nom, sinon la
    // statique de Fluent ; puis les teintes
    // retouchées à la main dans le dialogue, qui remplacent la teinte de l'indice correspondant — verrou ou pas, calcul
    // extrême ou pas (relevé avec torsion 91 et dynamisme −71).
    public static string[] Ramp(ModernTheme theme)
    {
        var ramp = theme.Key is null ? [.. Predefined.GetValueOrDefault(theme.Name, Default)] : theme.PrimaryLocked ? Locked(theme.Key) : Brand(theme.Key, theme.HueTorsion, theme.Vibrancy);
        // Les overrides de l'archive sont déjà réduits à « rrggbb » en minuscules, ou null (Loading/Msapr.Hex)
        if (theme.Overrides is not { } overrides) return ramp;
        for (var i = 0; i < ramp.Length && i < overrides.Count; i++)
            if (overrides[i] is { } hex) ramp[i] = hex;
        return ramp;
    }

    // Rampe de marque : clé (#rrggbb), torsion et dynamisme tels que l'archive les porte (−100…100 dans Studio). Le dynamisme alimente
    // les DEUX points de contrôle (darkCp = lightCp), à la différence des défauts de Fluent (2/3 et 1/3).
    // 16 teintes, indices 10 à 160 : Darker70…Darker10 = 10…70, Primary = 80, Lighter10…Lighter80 = 90…160.
    public static string[] Brand(string key, double torsion, double vibrancy)
    {
        var cp = vibrancy / 100;
        return HexColors(key, HexToLch(key), cp, cp, torsion / 100);
    }

    // Thème dont la couleur principale est verrouillée (ThemePrimaryColorLocked) : Primary est la clé telle quelle, pas
    // recalée sur l'échelle de luminance de la rampe (c'est cette échelle qui assure le contraste dans le calcul de Fluent).
    // Les 15 autres teintes sont la clé mélangée à noir et à blanc, canal par canal en sRGB 8 bits, par pas de 10 % ;
    // torsion et dynamisme sont ignorés — leurs entrées sont désactivées dans Studio.
    public static string[] Locked(string key)
    {
        var rgb = HexToBytes(key);
        var shades = new List<string>(16);
        for (var i = 7; i >= 1; i--) shades.Add(Mix(c => c * (1 - i / 10.0)));
        shades.Add(Hex(rgb));
        for (var i = 1; i <= 8; i++) shades.Add(Mix(c => c + (255 - c) * i / 10.0));
        return shades.ToArray();

        string Mix(Func<int, double> channel) => Hex([.. rgb.Select(c => (int)Math.Round(channel(c), MidpointRounding.AwayFromZero))]);
    }

    // Couleur du texte sur Primary : noire si sa luminosité YIQ (299·R + 587·G + 114·B) / 1000 atteint 128, blanche sinon.
    // Relevé au player sur 17 thèmes (prédéfinis, verrouillés, calculés) : frontière entre 127 (blanc) et 128 (noir) ; un
    // seuil de contraste WCAG se trompe sur #767676, #7f7f7f, #00a000 et #6a7a7f.
    public static string Foreground(string key)
    {
        var rgb = HexToBytes(key);
        return 299 * rgb[0] + 587 * rgb[1] + 114 * rgb[2] >= 128_000 ? "000000" : "ffffff";
    }

    // 16 teintes en hex minuscules, sans #, de l'indice 10 à l'indice 160
    static string[] HexColors(string keyColor, double[] lch, double darkCp, double lightCp, double hueTorsion)
    {
        // La courbe : deux Béziers quadratiques raccordés à la clé en Lab, du noir à la clé puis de la clé au blanc. Son
        // point de contrôle a la L* de la clé ramenée vers l'extrémité d'autant que le point de contrôle est grand.
        var key = LchToLab(lch);
        var (l, a, b) = (key[0], key[1], key[2]);
        double[][][] curves =
        [
            [[0, 0, 0], [l * (1 - darkCp), a, b], [l, a, b]],
            [[l, a, b], [l + (100 - l) * lightCp, a, b], [100, 0, 0]],
        ];

        // Échantillons réguliers en t de chaque Bézier, tournés par l'hélice, doublons consécutifs supprimés.
        // divisions = ceil(24 · (1 + |torsion || 1) / 2) : une torsion à 0 vaut 1 dans le `||` de Fluent, d'où 24.
        var divisions = (int)Math.Ceiling(24 * (1 + Math.Abs(hueTorsion == 0 ? 1 : hueTorsion)) / 2);
        var points = new List<double[]>();
        foreach (var curve in curves)
            for (var d = 0; d <= divisions; d++)
            {
                var p = OnHelix(OnBezier(curve, d / (double)divisions), hueTorsion, l);
                if (points.Count > 0 && points[^1].SequenceEqual(p)) continue;
                points.Add(p);
            }

        // L* cibles des 16 teintes : deux segments linéaires entre min et max de la table d'ancrage de la teinte HSL de la
        // clé, le centre de cette table tombant à l'indice 2. linearity vaut 1 pour Power Apps (le défaut de Fluent est
        // 0,75) : la composante logarithmique ne pèse pas et l'échelle ne dépend que de la teinte HSL. Chaque cible est
        // bornée à [min, max]. Relevé au player : les apps portent la rampe de cette échelle, pas celle de 0,75.
        const double linearity = 1;
        var snap = Snapping(HexToHue(keyColor));
        var (min, max) = (snap[0] * 100, snap[2] * 100);
        var linear = LinearThroughPoint(min, max, snap[1] * 100, 16);
        var log = LogSpace(Math.Log10(0), Math.Log10(100), 16);
        var shades = new string[16];
        var c = 0;
        for (var i = 0; i < 16; i++)
        {
            var target = Math.Min(max, Math.Max(min, log[i] * (1 - linearity) + linear[i] * linearity));
            // Le parcours suppose les L* croissantes le long des points. Avec une vibrance négative la courbe ne l'est pas :
            // Fluent peut sortir du tableau (une exception), on s'arrête au dernier point plutôt que de planter.
            while (c + 1 < points.Count && target > points[c + 1][0]) c++;
            if (c + 1 >= points.Count) { shades[i] = LabToHex(points[^1]); continue; }
            var (l1, a1, b1) = (points[c][0], points[c][1], points[c][2]);
            var (l2, a2, b2) = (points[c + 1][0], points[c + 1][1], points[c + 1][2]);
            var u = (target - l1) / (l2 - l1);
            shades[i] = LabToHex(SnapIntoGamut([l1 + (l2 - l1) * u, a1 + (a2 - a1) * u, b1 + (b2 - b1) * u]));
        }
        return shades;
    }

    static double[] OnBezier(double[][] p, double t)
    {
        var k = 1 - t;
        double[] w = [k * k, 2 * k * t, t * t];
        return [.. Enumerable.Range(0, 3).Select(i => p[0][i] * w[0] + p[1][i] * w[1] + p[2][i] * w[2])];
    }

    // Hélice : la teinte pivote d'autant plus que la L* s'écarte de celle de la clé (décalage nul à L* = L* de la clé)
    static double[] OnHelix(double[] lab, double torsion, double torsionT0)
    {
        var lch = LabToLch(lab);
        return LchToLab([lch[0], lch[1], lch[2] + torsion * (lab[0] - torsionT0)]);
    }

    static double[] LinearThroughPoint(double start, double end, double inBetween, int samples)
    {
        var index = (int)Math.Floor((samples - 1) * (inBetween - start) / (end - start));
        var result = new double[samples];
        result[0] = start;
        result[index] = inBetween;
        result[samples - 1] = end;
        var before = (inBetween - start) / index;
        var after = (end - inBetween) / (samples - 1 - index);
        for (var i = 1; i < index; i++) result[i] = start + i * before;
        for (var i = index + 1; i < samples - 1; i++) result[i] = inBetween + (i - index) * after;
        return result;
    }

    static double[] LogSpace(double min, double max, int n)
    {
        var a = min <= 0 ? 0 : Math.Log(min);
        var b = Math.Log(max);
        var delta = (b - a) / n;
        var result = new double[n + 1];
        for (var i = 0; i < n; i++) result[i] = Math.Exp(a + delta * i);
        result[n] = Math.Exp(b);
        return result;
    }

    // Ramène la couleur dans le gamut sRGB en tenant L* et teinte : dichotomie sur la chroma, comme Fluent
    static double[] SnapIntoGamut(double[] lab)
    {
        var lch = LabToLch(lab);
        var (l, chroma, h) = (lch[0], lch[1], lch[2]);
        if (InSrgb(l, chroma, h)) return lab;
        var (hi, lo) = (chroma, 0d);
        var c = chroma / 2;
        while (hi - lo > 0.0001)
        {
            if (InSrgb(l, c, h)) lo = c; else hi = c;
            c = (hi + lo) / 2;
        }
        return LchToLab([l, c, h]);

        // ε de Fluent : 0,000005 par canal
        static bool InSrgb(double l, double c, double h) =>
            LchToSrgb([l, c, h]).All(v => v >= -0.000005 && v <= 1 + 0.000005);
    }

    static double[] LchToSrgb(double[] lch) => GamSrgb(XyzToLinSrgb(D50ToD65(LabToXyz(LchToLab(lch)))));
    static double[] LabToSrgb(double[] lab) => GamSrgb(XyzToLinSrgb(D50ToD65(LabToXyz(lab))));
    static string LabToHex(double[] lab) => SrgbToHex(LabToSrgb(lab));
    static double[] HexToLch(string hex) => LabToLch(XyzToLab(D65ToD50(LinSrgbToXyz(LinSrgb(HexToRgb(hex))))));

    // Transfert sRGB étendu (la partie linéaire est réfléchie sur l'axe des négatifs), aller et retour
    static double[] LinSrgb(double[] rgb) => [.. rgb.Select(v =>
    {
        var abs = Math.Abs(v);
        var sign = v < 0 ? -1 : 1;
        return abs < 0.04045 ? v / 12.92 : sign * Math.Pow((abs + 0.055) / 1.055, 2.4);
    })];

    static double[] GamSrgb(double[] rgb) => [.. rgb.Select(v =>
    {
        var abs = Math.Abs(v);
        var sign = v < 0 ? -1 : 1;
        return abs > 0.0031308 ? sign * (1.055 * Math.Pow(abs, 1 / 2.4) - 0.055) : 12.92 * v;
    })];

    static double[] XyzToLab(double[] xyz)
    {
        const double ε = 216d / 24389, κ = 24389d / 27;
        double[] white = [0.96422, 1.0, 0.82521]; // blanc D50
        var f = xyz.Select((v, i) => v / white[i])
            .Select(x => x > ε ? Math.Cbrt(x) : (κ * x + 16) / 116).ToArray();
        return [116 * f[1] - 16, 500 * (f[0] - f[1]), 200 * (f[1] - f[2])];
    }

    static double[] LabToXyz(double[] lab)
    {
        const double ε = 216d / 24389, κ = 24389d / 27;
        double[] white = [0.96422, 1.0, 0.82521];
        var f1 = (lab[0] + 16) / 116;
        double[] f = [lab[1] / 500 + f1, f1, f1 - lab[2] / 200];
        double CubeOrLinear(double x) => Math.Pow(x, 3) > ε ? Math.Pow(x, 3) : (116 * x - 16) / κ;
        double[] xyz = [CubeOrLinear(f[0]), lab[0] > κ * ε ? Math.Pow(f1, 3) : lab[0] / κ, CubeOrLinear(f[2])];
        return [.. xyz.Select((v, i) => v * white[i])];
    }

    static double[] LabToLch(double[] lab)
    {
        var h = Math.Atan2(lab[2], lab[1]) * 180 / Math.PI;
        return [lab[0], Math.Sqrt(lab[1] * lab[1] + lab[2] * lab[2]), h >= 0 ? h : h + 360];
    }

    static double[] LchToLab(double[] lch) =>
        [lch[0], lch[1] * Math.Cos(lch[2] * Math.PI / 180), lch[1] * Math.Sin(lch[2] * Math.PI / 180)];

    // Matrices de conversion de csswg.ts (D65 pour sRGB, adaptation Bradford D65↔D50)
    static double[] LinSrgbToXyz(double[] v) => Mul([[0.41239079926595934, 0.357584339383878, 0.1804807884018343],
        [0.21263900587151027, 0.715168678767756, 0.07219231536073371],
        [0.01933081871559182, 0.11919477979462598, 0.9505321522496607]], v);
    static double[] XyzToLinSrgb(double[] v) => Mul([[3.2409699419045226, -1.537383177570094, -0.4986107602930034],
        [-0.9692436362808796, 1.8759675015077202, 0.04155505740717559],
        [0.05563007969699366, -0.20397695888897652, 1.0569715142428786]], v);
    static double[] D65ToD50(double[] v) => Mul([[1.0479298208405488, 0.022946793341019088, -0.05019222954313557],
        [0.029627815688159344, 0.990434484573249, -0.01707382502938514],
        [-0.009243058152591178, 0.015055144896577895, 0.7518742899580008]], v);
    static double[] D50ToD65(double[] v) => Mul([[0.9554734527042182, -0.023098536874261423, 0.0632593086610217],
        [-0.028369706963208136, 1.0099954580058226, 0.021041398966943008],
        [0.012314001688319899, -0.020507696433477912, 1.3303659366080753]], v);

    static double[] Mul(double[][] m, double[] v) => [.. m.Select(r => r.Select((x, i) => x * v[i]).Sum())];

    // [min, centre, max] en fraction de 1 pour une teinte HSL. La table de Fluent n'a que 360 entrées (0…359) : une teinte
    // arrondie à 360 (clé quasi rouge pur) retombe sur 359 au lieu de sortir du tableau.
    static readonly Lazy<double[][]> SnapTable = new(() =>
    {
        using var stream = typeof(BrandPalette).Assembly.GetManifestResourceStream("reference/hue-snapping.json")
            ?? throw new InvalidOperationException(T($"reference/hue-snapping.json absent de l'assembly"));
        var rows = JsonDocument.Parse(stream).RootElement.EnumerateArray()
            .Select(r => r.EnumerateArray().Select(v => v.GetDouble()).ToArray()).ToArray();
        if (rows.Length != 360 || rows.Any(r => r.Length != 3)) throw new InvalidOperationException(T($"hue-snapping.json : 360 triplets attendus"));
        return rows;
    });
    static double[] Snapping(int hue) => SnapTable.Value[Math.Min(hue, 359)];

    // Teinte HSL entière de la clé. hexToHue de Fluent lit les hex à des offsets fixes depuis le # : une clé sans # est mal
    // découpée, chez Fluent comme ici. Studio écrit toujours un # (Relevé : ModernThemes.json).
    static int HexToHue(string hex)
    {
        double Ch(int at) => at + 1 < hex.Length && int.TryParse(hex.Substring(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) ? v / 255.0 : 0;
        var (r, g, b) = (Ch(1), Ch(3), Ch(5));
        var (cmax, cmin) = (Math.Max(r, Math.Max(g, b)), Math.Min(r, Math.Min(g, b)));
        var delta = cmax - cmin;
        var hue = delta switch
        {
            0 => 0,
            var d when cmax == r => ((g - b) / d % 6) * 60,
            var d when cmax == g => ((b - r) / d + 2) * 60,
            var d => ((r - g) / d + 4) * 60,
        };
        if (hue < 0) hue += 360;
        return (int)Math.Round(hue);
    }

    // #rrggbb (ou rrggbb) → composantes 0…1, comme hex_to_sRGB de Fluent (# facultatif, premiers hex rencontrés)
    static double[] HexToRgb(string hex)
    {
        var s = hex.TrimStart('#');
        return [.. Enumerable.Range(0, 3).Select(i => Convert.ToInt32(s.Substring(i * 2, 2), 16) / 255.0)];
    }

    static int[] HexToBytes(string hex)
    {
        var s = hex.TrimStart('#');
        return [.. Enumerable.Range(0, 3).Select(i => Convert.ToInt32(s.Substring(i * 2, 2), 16))];
    }

    // Lab → hex : sRGB par canal, floor(x · 256) borné à 0…255 — le floor de Fluent, pas un arrondi
    static string SrgbToHex(double[] rgb) => string.Concat(rgb.Select(v =>
        (v < 0 ? 0 : (int)Math.Floor(v >= 1 ? 255 : v * 256)).ToString("x2", CultureInfo.InvariantCulture)));

    static string Hex(int[] bytes) => string.Concat(bytes.Select(c =>
        Math.Min(255, Math.Max(0, c)).ToString("x2", CultureInfo.InvariantCulture)));
}
