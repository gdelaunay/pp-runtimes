// Contrôles et fonctions mobiles dans le player web (RAPPORT-PLAYER-WEB.md, fixture Mobile) : ReadNFC échoue (erreur
// rendue si la gestion des erreurs est active, bandeau rose et blank sinon), ShowHostInfo pose un bandeau gris, le clic
// d'un bouton MR un bandeau jaune — bandeaux intégrés : une fois par session (Once), jusqu'à la fermeture (Timeout 0).
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class MobileTests
{
    const string NfcError = "Échec de ReadNFC : la lecture de la balise n’est pas prise en charge dans le navigateur Web.";
    const string HostInfo = "La page de statut hors connexion s’applique uniquement lors de l’exécution de l’application sur un lecteur mobile ou Windows.";
    const string MrView = "Pour afficher cet objet dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations.";
    const string MrMeasure = "Pour effectuer une mesure dans votre espace, ouvrez cette application dans l’application mobile Power Apps d’un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations.";
    const string MrAnnotate = "Pour marquer votre espace, ouvrez cette application dans l’application mobile Power Apps sur un appareil compatible avec la réalité mixte. Cliquez ici pour afficher la configuration requise de l’appareil et obtenir plus d’informations.";

    // Gestion des erreurs active (le défaut) : l'erreur est rendue, lue par la formule (lblB du relevé), sans bandeau
    [Fact]
    public async Task ReadNfcReturnsError()
    {
        var runtime = new Runtime(Fixtures.Load("Mobile"));
        var error = Assert.IsType<ErrorValue>(await runtime.EvalAsync(null, "ReadNFC()", true, null));
        Assert.Equal(NfcError, Assert.Single(error.Errors).Message);
        Assert.Empty(runtime.Notifications);
        // Le record est typé comme dans la doc : Identifier (texte), NDEFRecords (table)
        Assert.Equal(NfcError, Assert.Single(Assert.IsType<ErrorValue>(await runtime.EvalAsync(null, "ReadNFC().Identifier", true, null)).Errors).Message);
    }

    // Gestion des erreurs désactivée : bandeau rose et record vide (lblB « null » du relevé)
    [Fact]
    public async Task ReadNfcNotifiesWithoutErrorHandling()
    {
        var runtime = new Runtime(Fixtures.Load("Mobile") with { ErrorHandling = false });
        Assert.IsType<BlankValue>(await runtime.EvalAsync(null, "ReadNFC()", true, null));
        Assert.Equal(NfcError, Assert.Single(runtime.Notifications));
    }

    [Fact]
    public async Task ShowHostInfoNotifies()
    {
        var runtime = new Runtime(Fixtures.Load("Mobile"));
        Assert.True(await runtime.EvalAsync(null, "ShowHostInfo(HostInfo.OfflineSync)", true, null) is BooleanValue { Value: true });
        Assert.Equal(HostInfo, Assert.Single(runtime.Notifications));
    }

    // Clic d'un bouton MR : bandeau jaune (Warning), puis son OnSelect ; une fois par session, jusqu'à la fermeture
    [Theory]
    [InlineData("mrAffiche", MrView)]
    [InlineData("mrForme", MrView)]
    [InlineData("mrMesure", MrMeasure)]
    [InlineData("mrNote", MrAnnotate)]
    public async Task MrClickNotifies(string control, string message)
    {
        var runtime = new Runtime(Fixtures.Load("Mobile")) { OnUpdate = _ => { } };
        await runtime.StartAsync();
        var batches = new List<Publication>();
        runtime.OnUpdate = batches.Add;
        Assert.Null(await runtime.SelectAsync(control));
        Assert.Equal(message, Assert.Single(runtime.Notifications));
        var effect = Assert.Single(batches.SelectMany(b => b.Effects ?? []));
        Assert.Equal("notify", effect.Kind);
        Assert.Equal("Warning", effect.Type);
        Assert.Equal(0d, effect.Timeout);
        Assert.True(effect.Once);
    }

    // Le bandeau ne remplace pas l'OnSelect du bouton (mrAffiche compte ses clics)
    [Fact]
    public async Task MrClickStillRunsOnSelect()
    {
        var runtime = new Runtime(Fixtures.Load("Mobile")) { OnUpdate = _ => { } };
        await runtime.StartAsync();
        Assert.Null(await runtime.SelectAsync("mrAffiche"));
        Assert.Equal(1d, (await runtime.EvalAsync(null, "gClics", false, null)).ToObject());
    }

    // ReadNFC et ShowHostInfo depuis l'OnSelect d'un bouton : l'erreur de ReadNFC sort de l'action (gestion active,
    // pas de bandeau — les erreurs autres que les écritures ne sont pas notifiées), ShowHostInfo notifie
    [Fact]
    public async Task FunctionsFromButton()
    {
        var runtime = new Runtime(Fixtures.Load("Mobile")) { OnUpdate = _ => { } };
        await runtime.StartAsync();
        Assert.Equal(NfcError, await runtime.SelectAsync("btnNFC"));
        Assert.Empty(runtime.Notifications);
        Assert.Null(await runtime.SelectAsync("btnHost"));
        Assert.Equal(HostInfo, Assert.Single(runtime.Notifications));
    }
}