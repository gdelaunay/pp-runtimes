// Erreur non gérée d'une action : notifiée comme dans Studio (vérifié dans Power Apps pour les écritures)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class NotificationTests
{
    [Theory]
    [InlineData("Collect('Projets pp', {Nom: Concat(Sequence(201), \"a\")})", "Collect")]
    [InlineData("UpdateIf('Projets pp', true, {Nom: Concat(Sequence(201), \"a\")})", "Patch")]
    public async Task UnhandledWriteError(string formula, string function)
    {
        var runtime = new Runtime(Fixtures.Load("Donnees"));
        await runtime.EvalAsync(null, "Collect('Projets pp', {Nom: \"Alpha\"})", true, null);
        Assert.IsType<ErrorValue>(await runtime.EvalAsync(null, formula, true, null));
        Assert.Equal($"Erreur réseau lors de l’utilisation de la fonction {function} : [Projets pp] La longueur doit être comprise entre 0 et 200",
            Assert.Single(runtime.Notifications));
    }

    // Nombre hors de MinValue…MaxValue : rejeté à l'écriture d'une table, avec le message de Validate ; la borne passe
    [Fact]
    public async Task OutOfRangeRejected()
    {
        var runtime = new Runtime(Fixtures.Load("Donnees"));
        Assert.IsType<ErrorValue>(await runtime.EvalAsync(null, "Collect('Projets pp', {Nom: \"x\", Priorité: 99})", true, null));
        Assert.Equal("Erreur réseau lors de l’utilisation de la fonction Collect : [Projets pp] La valeur doit être de 0 à 20",
            Assert.Single(runtime.Notifications));
        Assert.IsNotType<ErrorValue>(await runtime.EvalAsync(null, "Collect('Projets pp', {Nom: \"y\", Priorité: 20})", true, null));    }

    [Fact]
    public async Task HandledErrorIsNotNotified()
    {
        var runtime = new Runtime(Fixtures.Load("Donnees"));
        await runtime.EvalAsync(null, "IfError(Collect('Projets pp', {Nom: Concat(Sequence(201), \"a\")}), false)", true, null);
        await runtime.EvalAsync(null, "IsError(1/0)", false, null);
        Assert.Empty(runtime.Notifications);
    }
}
