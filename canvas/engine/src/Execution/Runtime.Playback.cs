// Lecteurs Audio et Video : la lecture se joue dans le navigateur, qui rapporte son état (PlaybackAsync). Sorties Time, Duration,
// Paused et événements OnStart, OnPause, OnEnd relevés au player (RELEVES-STUDIO-3) : avant lecture, Time 0 et Paused vrai,
// Duration connue dès les métadonnées ; Time suit les avancées rapportées, pas la position exacte ; à la fin, Paused reste faux
// et OnPause n'est pas joué. Un état par contrôle, pas par ligne de galerie.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    public enum PlaybackEvent { Start, Pause, End }

    readonly Dictionary<string, (double Time, double Duration, bool Paused)> _playback = new(StringComparer.Ordinal);

    static readonly (double, double, bool) Stopped = (0, 0, true);

    static bool IsPlayer(Element e) => e.Control is "Audio" or "Video";

    // Time, Duration, Paused d'un lecteur
    FormulaValue? PlaybackProperty(Element e, string property)
    {
        if (!IsPlayer(e) || property is not ("Time" or "Duration" or "Paused")) return null;
        Track("m:" + e.Name);
        var (time, duration, paused) = _playback.GetValueOrDefault(e.Name, Stopped);
        return property switch
        {
            "Time" => FormulaValue.New(time),
            "Duration" => FormulaValue.New(duration),
            _ => FormulaValue.New(paused),
        };
    }

    // État rapporté par le navigateur, puis l'événement qui l'accompagne (OnStart, OnPause, OnEnd)
    public Task<string?> PlaybackAsync(string target, double time, double duration, bool paused, PlaybackEvent? happened) =>
        ActAsync(target, false, async (e, _) =>
        {
            if (!IsPlayer(e)) return FormulaValue.New(true);
            if (_playback.GetValueOrDefault(e.Name, Stopped) != (time, duration, paused))
            {
                _playback[e.Name] = (time, duration, paused);
                Invalidate("m:" + e.Name);
            }
            return happened is { } h ? await RunAsync(e, "On" + h) : FormulaValue.New(true);
        });
}
