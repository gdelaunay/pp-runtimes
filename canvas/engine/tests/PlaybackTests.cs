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
}
