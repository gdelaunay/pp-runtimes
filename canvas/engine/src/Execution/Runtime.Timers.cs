// Timers, sur une horloge virtuelle (en ms) : le temps n'avance qu'à la fin d'une étape de test, quand le runtime n'a plus
// rien à faire, jusqu'à la prochaine échéance. Avec l'horloge de l'hôte (Clock, temps réel) : seules les échéances passées
// sont atteintes, l'hôte rappelle AdvanceTimersAsync à la prochaine (NextTimerEnd). Un timer démarre (OnTimerStart) quand son écran s'affiche avec AutoStart, ou
// quand Start passe à vrai ; son échéance est son démarrage plus Duration. À l'échéance : OnTimerEnd, puis redémarrage s'il
// est en Repeat. Value : temps écoulé depuis le démarrage, relevé à chaque avancée. Timers des autres écrans en pause (AutoPause).
// Comportements relevés dans Power Apps : OnTimerStart voit la valeur précédente (fin de cycle, ou 0 au premier démarrage) ;
// Start à faux fige Value et le démarrage suivant reprend là où le timer s'était arrêté ; Reset arrête le timer et remet Value à 0.
using Microsoft.PowerFx.Types;
using PpCanvas.Model;

namespace PpCanvas.Execution;

sealed partial class Runtime
{
    double _now;

    // Horloge de l'hôte (ms) ; sans elle, horloge virtuelle qui avance d'échéance en échéance
    public Func<double>? Clock { get; set; }
    double Now => Clock?.Invoke() ?? _now;

    // Prochaine échéance des timers de l'écran courant ; aucun timer en cours : null
    public double? NextTimerEnd => CurrentScreen == null ? null
        : TimersOn(CurrentScreen).Where(t => _running.ContainsKey(t.Name)).Select(t => (double?)_running[t.Name].End).Min();
    // Réveil de l'hôte : la prochaine échéance, ou dans une seconde si elle est plus loin (Value suit le temps, le texte du timer
    // compte les secondes)
    public double? NextTimerWake => NextTimerEnd is { } end ? Math.Min(end, Now + 1000) : null;

    // Timer en cours → (démarrage, échéance) ; Start lu à la dernière observation
    readonly Dictionary<string, (double Start, double End)> _running = new(StringComparer.Ordinal);
    readonly Dictionary<string, bool> _starts = new(StringComparer.Ordinal);
    // Value affichée : mise à jour à chaque avancée du temps seulement (dans Power Apps, jamais de valeur intermédiaire relevée)
    readonly Dictionary<string, double> _values = new(StringComparer.Ordinal);
    // Timer arrêté par Start à faux → temps écoulé, repris au démarrage suivant
    readonly Dictionary<string, double> _paused = new(StringComparer.Ordinal);

    // Écrans déjà affichés une fois : leurs curseurs ont joué leur OnChange d'affichage
    readonly HashSet<string> _shown = new(StringComparer.Ordinal);

    void ResetTimers()
    {
        _shown.Clear();
        _now = 0;
        _running.Clear();
        _starts.Clear();
        _values.Clear();
        _paused.Clear();
    }

    List<Element> TimersOn(string screen) => _elements.Values.Where(e => e.Control == "Timer" && e.Screen == screen).ToList();

    async Task<bool> IsTrueAsync(Element e, string property) => await PropertyAsync(e, property, FormulaType.Boolean) is BooleanValue { Value: true };

    async Task<FormulaValue> StartTimerAsync(Element timer)
    {
        if (_running.ContainsKey(timer.Name)) return FormulaValue.New(true);
        var duration = await PropertyAsync(timer, "Duration", FormulaType.Number) is NumberValue n ? Math.Max(n.Value, 0) : 60000;
        var elapsed = _paused.Remove(timer.Name, out var p) ? Math.Min(p, duration) : 0;
        var now = Now;
        _running[timer.Name] = (now - elapsed, now - elapsed + duration);
        return await RunAsync(timer, "OnTimerStart");
    }

    void StopTimer(string name)
    {
        if (_running.Remove(name, out var run)) _paused[name] = Clock != null ? Now - run.Start : _values.GetValueOrDefault(name);
    }

    // Reset(timer) : arrêté, Value à 0
    void ResetTimer(string name)
    {
        _running.Remove(name);
        _paused.Remove(name);
        if (_values.Remove(name)) Invalidate("t:" + name);
    }

    // Value d'un timer : temps écoulé depuis son démarrage, 0 avant le premier
    FormulaValue? TimerProperty(Element e, string property)
    {
        if (e.Control != "Timer" || property != "Value") return null;
        Track("t:" + e.Name);
        return FormulaValue.New(_values.GetValueOrDefault(e.Name));
    }

    // Écran affiché : timers en AutoStart ou dont Start est vrai
    async Task<FormulaValue> ShowTimersAsync(string screen)
    {
        foreach (var timer in TimersOn(screen))
        {
            var start = _starts[timer.Name] = await IsTrueAsync(timer, "Start");
            if ((start || await IsTrueAsync(timer, "AutoStart")) && await StartTimerAsync(timer) is ErrorValue error) return error;
        }
        return FormulaValue.New(true);
    }

    // Premier affichage d'un écran : chaque curseur joue son OnChange, une fois, deux si Default diffère de Min (le curseur prend
    // Min puis Default, relevé au player). Pas rejoué au retour sur l'écran.
    async Task<FormulaValue> ShowSlidersAsync(string screen)
    {
        if (!_shown.Add(screen)) return FormulaValue.New(true);
        foreach (var slider in _elements.Values.Where(e => e.Control == "Classic/Slider" && e.Screen == screen))
        {
            var min = await PropertyAsync(slider, "Min", FormulaType.Number) is NumberValue lo ? lo.Value : 0;
            var start = await PropertyAsync(slider, "Default", FormulaType.Number) is NumberValue d ? d.Value : min;
            for (var i = start != min ? 2 : 1; i > 0; i--)
                if (await RunAsync(slider, "OnChange") is ErrorValue error) return error;
        }
        return FormulaValue.New(true);
    }

    // Fin d'une étape : Start passé à vrai (démarrage) ou à faux (arrêt), puis le temps avance jusqu'à la prochaine échéance des
    // timers de l'écran courant (horloge de l'hôte : le temps présent, si l'échéance est passée) ; ceux qui l'atteignent se terminent. Puis, comme après une action, Runtime.Recalc
    public async Task<FormulaValue> AdvanceTimersAsync()
    {
        var result = await TickAsync();
        await SettleAsync();
        return result;
    }

    async Task<FormulaValue> TickAsync()
    {
        if (CurrentScreen == null) return FormulaValue.New(true);
        var timers = TimersOn(CurrentScreen);
        foreach (var timer in timers)
        {
            var start = await IsTrueAsync(timer, "Start");
            var was = _starts.GetValueOrDefault(timer.Name);
            _starts[timer.Name] = start;
            if (start && !was && await StartTimerAsync(timer) is ErrorValue error) return error;
            if (!start && was) StopTimer(timer.Name);
        }
        var running = timers.Where(t => _running.ContainsKey(t.Name)).ToList();
        if (running.Count == 0) return FormulaValue.New(true);
        var next = running.Min(t => _running[t.Name].End);
        if (Clock == null) _now = next;
        var now = Now;
        // Value : temps écoulé ; avec l'horloge de l'hôte, relevé à chaque réveil (relevé au player : 6634 après environ 6 s)
        foreach (var timer in running)
        {
            _values[timer.Name] = Math.Min(now, _running[timer.Name].End) - _running[timer.Name].Start;
            Invalidate("t:" + timer.Name);
        }
        if (next > now) return FormulaValue.New(true);
        foreach (var timer in running.Where(t => _running[t.Name].End <= now))
        {
            _running.Remove(timer.Name);
            if (await RunAsync(timer, "OnTimerEnd") is ErrorValue end) return end;
            if (await IsTrueAsync(timer, "Repeat") && await StartTimerAsync(timer) is ErrorValue restart) return restart;
        }
        return FormulaValue.New(true);
    }
}
