// Relations N-N lues et écrites en direct (Data/Dataverse) contre l'environnement de PP_CANVAS_ENV (Live) — DataWorld sert le
// schéma de la fixture N2N (rapport réel Essais pp ↔ Contacts) et le seed d'un essai E1 lié à Anne. Chaque cas crée ses propres
// lignes (code unique), les associe, les relit par la navigation des deux côtés, puis nettoie (la suppression d'une ligne retire
// ses associations côté serveur).
using Microsoft.PowerFx.Types;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Typing;

namespace PpCanvas.Tests;

public class DataverseN2NTests
{
    static Runtime Live(params string[] scripts)
    {
        var app = Fixtures.Load("N2N");
        var context = RunContext.Empty with { Store = new Dataverse(new Uri(LiveFactAttribute.Url(LiveFactAttribute.Tables)!), app.Data).Store };
        return new Runtime(app, scripts.Select(s => new Script(s)), context);
    }

    static async Task<FormulaValue> Eval(Runtime runtime, string formula, bool behavior = false) =>
        await runtime.EvalAsync(null, formula, behavior, null);

    static async Task Ok(Runtime runtime, string formula) =>
        Assert.IsNotType<ErrorValue>(await Eval(runtime, formula, true));

    [LiveFact]
    // Le seed (E1 ↔ Anne) se lit par la navigation
    public async Task ReadSeedAssociation() => Assert.Equal("Anne", Text(await Eval(Live(),
        """First(First(Filter('Essais pp', Libellé = "E1")).Contacts).'Last Name'""")));

    [LiveFact]
    // Associer, lire des deux côtés, dissocier — une ligne créée par le test, nettoyée à la fin
    public async Task AssociateReadDissociate()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] steps =
        [
            $$"""Collect('Essais pp', {Libellé: "{{code}}"})""",
            $$"""Collect(Contacts, {'Last Name': "Al", Email: "{{code}}@x.fr"})""",
            $$"""Relate(LookUp('Essais pp', Libellé = "{{code}}").Contacts, LookUp(Contacts, Email = "{{code}}@x.fr"))""",
            $$"""CountRows(LookUp('Essais pp', Libellé = "{{code}}").Contacts) = 1""",
            $$"""CountRows(LookUp(Contacts, Email = "{{code}}@x.fr").'Essais pp') = 1""",
            $$"""Unrelate(LookUp('Essais pp', Libellé = "{{code}}").Contacts, LookUp(Contacts, Email = "{{code}}@x.fr"))""",
            $$"""IsEmpty(LookUp('Essais pp', Libellé = "{{code}}").Contacts)""",
        ];
        await Run(steps, code);
    }

    [LiveFact]
    // Association déjà présente refusée (le serveur répond 412, le runtime rend l'erreur), dissociation sans objet sans effet
    public async Task DuplicateRefusedAndUnrelateNoOp()
    {
        var code = $"RT-{Guid.NewGuid():N}"[..12];
        string[] steps =
        [
            $$"""Collect('Essais pp', {Libellé: "{{code}}"})""",
            $$"""Collect(Contacts, {'Last Name': "Al", Email: "{{code}}@x.fr"})""",
            $$"""Set(gE, LookUp('Essais pp', Libellé = "{{code}}").Contacts); Set(gC, LookUp(Contacts, Email = "{{code}}@x.fr"))""",
            $$"""Relate(gE, gC)""",
            $$"""IsError(Relate(gE, gC))""",                                   // déjà associé : refusé, comme Dataverse
            $$"""IsError(Unrelate(gE, LookUp(Contacts, Email = "absent@x.fr")))""", // cible absente du cache : ligne introuvable
        ];
        await Run(steps, code);
    }

    // Jeu les étapes comme des actions ; cleanup : retire les lignes créées (et leurs associations, côté serveur)
    async Task Run(string[] steps, string code)
    {
        var cleanup = new[] { $$"""RemoveIf(Contacts, StartsWith(Email, "{{code}}"))""", $$"""RemoveIf('Essais pp', Libellé = "{{code}}")""" };
        var runtime = Live([.. steps, .. cleanup]);
        try
        {
            foreach (var step in steps[..^1]) await Ok(runtime, step);
            Assert.True(await Eval(runtime, steps[^1], true) is BooleanValue { Value: true }, steps[^1]);
        }
        finally
        {
            foreach (var step in cleanup) await Eval(runtime, step, true);
        }
    }

    static string? Text(FormulaValue value) => value is StringValue s ? s.Value : value is ErrorValue e ? Runtime.Errors(e) : null;
}
