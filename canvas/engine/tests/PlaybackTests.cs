// Lecteurs Audio et Video (écran Detail de la fixture Runtime)
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;

namespace PpCanvas.Tests;

public class PlaybackTests
{
    // Media par défaut (SampleAudio, SampleVideo : ressources « Uri » du .msapr) : le fichier de remplacement de l'hôte
    // (RunContext.SampleUrl), blank s'il n'en a pas
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SampleMediaFromHost(bool known)
    {
        var context = RunContext.Empty with
        {
            MediaUrl = name => $"http://hote/media/{name}",
            SampleUrl = path => known ? $"http://hote{path}" : null,
        };
        var runtime = new Runtime(Fixtures.Load("Runtime"), context: context);
        var props = new Dictionary<string, FormulaValue>();
        runtime.OnUpdate = batch => { foreach (var (k, v) in batch.Props) props[k] = v; };
        await runtime.StartAsync();
        await runtime.EvalAsync(null, "Navigate(Detail)", true, null);
        if (known)
        {
            Assert.Equal("http://hote/ctrllib/audioPlayback/media/SampleAudio.mp3", Assert.IsType<StringValue>(props["audLecteur.Media"]).Value);
            Assert.Equal("http://hote/ctrllib/videoPlayback/media/SampleVideo.mp4", Assert.IsType<StringValue>(props["vidLecteur.Media"]).Value);
        }
        else
        {
            Assert.IsType<BlankValue>(props["audLecteur.Media"]);
            Assert.IsType<BlankValue>(props["vidLecteur.Media"]);
        }
    }

    // Taille d'une vidéo insérée (relevé : 484 × 272, Width et Height non posés)
    [Fact]
    public async Task VideoDefaultSize()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        var size = await runtime.EvalAsync(null, "vidLecteur.Width & \"×\" & vidLecteur.Height", false, null);
        Assert.Equal("484×272", Assert.IsType<StringValue>(size).Value);
    }

    static async Task<string> State(Runtime runtime) =>
        Assert.IsType<StringValue>(await runtime.EvalAsync(null,
            "JSON({T: audLecteur.Time, D: audLecteur.Duration, P: audLecteur.Paused, s: gLectures, p: gPauses, e: gFinsLecture})", false, null)).Value;

    // Relevé au player (RELEVES-STUDIO-3, Audio 3 à 6) : avant lecture Time 0 et Paused vrai ; OnStart à chaque lancement, reprise
    // comprise ; OnPause sur une pause seulement ; à la fin, OnEnd et Paused reste faux (le navigateur n'envoie pas d'OnPause)
    [Fact]
    public async Task OutputsAndEvents()
    {
        var runtime = new Runtime(Fixtures.Load("Runtime"));
        await runtime.StartAsync();
        await runtime.EvalAsync(null, "Navigate(Detail)", true, null);
        Assert.Equal("""{"D":0,"P":true,"T":0,"e":null,"p":null,"s":null}""", await State(runtime));
        Assert.Null(await runtime.PlaybackAsync("audLecteur", 0, 12.02, true, null));
        Assert.Equal("""{"D":12.02,"P":true,"T":0,"e":null,"p":null,"s":null}""", await State(runtime));
        await runtime.PlaybackAsync("audLecteur", 0, 12.02, false, Runtime.PlaybackEvent.Start);
        await runtime.PlaybackAsync("audLecteur", 1.5, 12.02, false, null);
        Assert.Equal("""{"D":12.02,"P":false,"T":1.5,"e":null,"p":null,"s":1}""", await State(runtime));
        await runtime.PlaybackAsync("audLecteur", 2, 12.02, true, Runtime.PlaybackEvent.Pause);
        await runtime.PlaybackAsync("audLecteur", 2, 12.02, false, Runtime.PlaybackEvent.Start);
        await runtime.PlaybackAsync("audLecteur", 12.02, 12.02, false, Runtime.PlaybackEvent.End);
        Assert.Equal("""{"D":12.02,"P":false,"T":12.02,"e":1,"p":1,"s":2}""", await State(runtime));
    }
}
