// Formulaires rendus (relevés Studio « Form / DataCard » et « Formulaire : Layout et NumberOfColumns », relevé du player
// « Form / DataCard », écran Screen11) : géométrie des cartes, modes, soumission et validation, erreur par carte
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class FormTests
{
    // Géométrie (relevé Screen11) : X = index de colonne × 266 (800 / 3), largeur déclarée 266, hauteur au contenu —
    // 99 en édition (ErrorMessage à 10), 76 pour la carte en vue (libellé à 27)
    [Fact]
    public async Task Geometry()
    {
        var (runtime, props) = await Started();
        await runtime.SelectAsync("bItem");
        Assert.Equal("0,0,266,99", await Box(runtime, "Projet_DataCard1"));
        Assert.Equal("266,0,266,99", await Box(runtime, "Version Number_DataCard1"));
        Assert.Equal("532,0,266,99", await Box(runtime, "Titre_DataCard1"));
        Assert.Equal("99", props["Titre_DataCard1.Height"]);

        // Hauteur mesurée du message d'erreur : la carte suit (relevé : 112 pendant la saisie qui suit l'erreur)
        await runtime.SelectAsync("bNew");
        await runtime.SelectAsync("bSubmit");
        props.Clear();
        Assert.Null(await runtime.MeasureAsync(new Dictionary<string, double> { ["ErrorMessage2"] = 23 }));
        Assert.Equal("112", props["Titre_DataCard1.Height"]);
    }

    // Une colonne (relevé Screen16) : cartes empilées, largeur déclarée conservée (266, pas 400), Y cumulés par ligne
    [Fact]
    public async Task OneColumn()
    {
        var (runtime, _) = await Started();
        Assert.Equal("0,0,266,99", await Box(runtime, "ProjetN"));
        Assert.Equal("0,99,266,76", await Box(runtime, "VersionN"));
        Assert.Equal("0,175,266,99", await Box(runtime, "TitreN"));
    }

    // Sans Item (mode Edit) : géométrie des cartes blank, Item publié blank (chargement côté front)
    [Fact]
    public async Task NoItem()
    {
        var (runtime, props) = await Started();
        Assert.Equal(",,,", await Box(runtime, "Titre_DataCard1"));
        Assert.Equal("", props["Form1.Item"]);
        await runtime.SelectAsync("bItem");
        Assert.Equal("532,0,266,99", await Box(runtime, "Titre_DataCard1"));
        Assert.NotEqual("", props["Form1.Item"]);
    }

    // Modes (relevé) : Edit 0, New 1, View 2 ; en View les propriétés lues de l'extérieur restent celles d'Edit, mais la
    // disposition suit le mode (ErrorMessage hors calcul : la carte Titre passe de 99 à 89)
    [Fact]
    public async Task Modes()
    {
        var (runtime, _) = await Started();
        await runtime.SelectAsync("bItem");
        Assert.Equal("Edit", await Eval(runtime, "Text(Form1.Mode)"));
        await runtime.SelectAsync("bView");
        Assert.Equal("View", await Eval(runtime, "Text(Form1.Mode)"));
        Assert.Equal("View", await Eval(runtime, "Form1.DisplayMode"));
        Assert.Equal("Edit", await Eval(runtime, "Text(Titre_DataCard1.DisplayMode)"));
        Assert.Equal("Edit", await Eval(runtime, "Text(DataCardValue3.DisplayMode)"));
        Assert.Equal("true", await Eval(runtime, "Text(StarVisible2.Visible)"));
        Assert.Equal("89", await Eval(runtime, "Text(Titre_DataCard1.Height)"));
        Assert.Equal("89", await Eval(runtime, "Text('Version Number_DataCard1'.Height)"));
        await runtime.SelectAsync("bNew");
        Assert.Equal("New", await Eval(runtime, "Text(Form1.Mode)"));
        Assert.Equal("false", await Eval(runtime, "Text(Form1.Valid)"));
        Assert.Equal("true", await Eval(runtime, "Text(IsBlank(DataCardValue3.Text))"));
    }

    // Soumission à vide en New (relevé) : rien d'écrit, Error et ErrorKind 11, OnFailure ; l'erreur de la carte est
    // « <DisplayName> est obligatoire. » ; elle reste après correction du champ, jusqu'à la soumission suivante
    [Fact]
    public async Task Validation()
    {
        var (runtime, _) = await Started();
        await runtime.SelectAsync("bNew");
        await runtime.SelectAsync("bSubmit");
        Assert.Equal("1", await Eval(runtime, "Text(CountRows(Taches))"));
        Assert.Equal("Validation", await Eval(runtime, "Text(Form1.ErrorKind)"));
        Assert.Equal("Une entrée est obligatoire ou la valeur d’une entrée n’est pas valide. Champ(s) présentant des problèmes : « Titre ». Veuillez la corriger et réessayer.",
            await Eval(runtime, "Form1.Error"));
        Assert.Equal("Titre est obligatoire.", await Eval(runtime, "Titre_DataCard1.Error"));
        Assert.Equal("failure", await Eval(runtime, "Last(colFs).e"));
        // Bandeau d'erreur posé par le player au texte de Error (relevé)
        Assert.Equal(await Eval(runtime, "Form1.Error"), Assert.Single(runtime.Notifications));

        await runtime.InputAsync("DataCardValue3.Text", FormulaValue.New("RS-form"));
        Assert.Equal("true", await Eval(runtime, "Text(Form1.Unsaved)"));
        Assert.Equal("true", await Eval(runtime, "Text(Form1.Valid)"));
        Assert.NotEqual("", await Eval(runtime, "Form1.Error"));
        Assert.Equal("", await Eval(runtime, "Titre_DataCard1.Error"));
    }

    // Soumission réussie (relevé) : OnSuccess en mode Edit, LastSubmit porte la ligne créée, le formulaire réaffiche son
    // Item (Updates.Titre = l'Item, pas la ligne créée) ; ResetForm vide LastSubmit et joue OnReset
    [Fact]
    public async Task SubmitAndReset()
    {
        var (runtime, _) = await Started();
        await runtime.SelectAsync("bItem");
        await runtime.SelectAsync("bNew");
        await runtime.InputAsync("DataCardValue3.Text", FormulaValue.New("RS-form"));
        await runtime.SelectAsync("bSubmit");
        Assert.Equal("2", await Eval(runtime, "Text(CountRows(Taches))"));
        Assert.Equal("Edit", await Eval(runtime, "Text(Form1.Mode)"));
        Assert.Equal("success", await Eval(runtime, "Last(colFs).e"));
        Assert.Equal("RS-form", await Eval(runtime, "Form1.LastSubmit.Titre"));
        Assert.Equal("Cadrage : rel_001", await Eval(runtime, "Form1.Updates.Titre"));
        Assert.Equal("false", await Eval(runtime, "Text(Form1.Unsaved)"));
        Assert.Equal("", await Eval(runtime, "Form1.Error"));

        await runtime.InputAsync("DataCardValue3.Text", FormulaValue.New("modif"));
        Assert.Equal("true", await Eval(runtime, "Text(Form1.Unsaved)"));
        await runtime.SelectAsync("bReset");
        Assert.Equal("false", await Eval(runtime, "Text(Form1.Unsaved)"));
        Assert.Equal("true", await Eval(runtime, "Text(IsBlank(Form1.LastSubmit))"));
        Assert.Equal("Cadrage : rel_001", await Eval(runtime, "Form1.Updates.Titre"));
        Assert.Equal("reset", await Eval(runtime, "Last(colFs).e"));
    }

    // L'erreur survit au repassage en Edit (relevé DOM) ; seule une soumission réussie ou ResetForm l'efface
    [Fact]
    public async Task ErrorSurvivesEditMode()
    {
        var (runtime, _) = await Started();
        await runtime.SelectAsync("bNew");
        await runtime.SelectAsync("bSubmit");
        Assert.NotEqual("", await Eval(runtime, "Form1.Error"));
        await runtime.SelectAsync("bEdit");
        Assert.NotEqual("", await Eval(runtime, "Form1.Error"));
        await runtime.SelectAsync("bReset");
        Assert.Equal("", await Eval(runtime, "Form1.Error"));
    }

    // Mode View : saisie refusée, SubmitForm sans effet
    [Fact]
    public async Task ViewIsReadOnly()
    {
        var (runtime, _) = await Started();
        await runtime.SelectAsync("bItem");
        await runtime.SelectAsync("bView");
        Assert.Null(await runtime.InputAsync("DataCardValue3.Text", FormulaValue.New("interdit")));
        Assert.Equal("Cadrage : rel_001", await Eval(runtime, "DataCardValue3.Text"));
        await runtime.SelectAsync("bSubmit");
        Assert.Equal("1", await Eval(runtime, "Text(CountRows(Taches))"));
        Assert.Equal("View", await Eval(runtime, "Text(Form1.Mode)"));
    }

    static async Task<string> Box(Runtime runtime, string card) =>
        string.Join(",", await Task.WhenAll(new[] { "X", "Y", "Width", "Height" }.Select(async p => await Eval(runtime, $"Text('{card}'.{p})"))));

    static async Task<string> Eval(Runtime runtime, string formula) =>
        await runtime.EvalAsync(null, formula, false, null) switch
        {
            StringValue s => s.Value,
            ErrorValue e => "erreur : " + string.Join(", ", e.Errors.Select(x => x.Message)),
            OptionSetValue o => o.Option,
            var v => v.ToObject()?.ToString() ?? "",
        };

    static async Task<(Runtime, Dictionary<string, string>)> Started()
    {
        var runtime = new Runtime(Fixtures.Load("Formulaires")) { Verify = true };
        var props = new Dictionary<string, string>();
        runtime.OnUpdate = batch =>
        {
            foreach (var (k, v) in batch.Props) props[k] = v.ToObject()?.ToString() ?? "";
        };
        await runtime.StartAsync();
        return (runtime, props);
    }
}
