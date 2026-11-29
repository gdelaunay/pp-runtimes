// Une UI branchée sur le runtime de dev : son propre Runtime (état de l'app), une file d'événements traités un à un (le moteur
// n'est pas thread-safe), un message par événement traité avec ce qui a changé. Protocole : docs/fr/protocol.md.
// Montant : {storage: {nom: lignes}} (données de SaveData gardées par le navigateur, premier message : la session démarre à sa
// réception), {seq, input, value} (saisie seule ; frappes en attente fusionnées), {seq, change}, {seq, select},
// {seq, pick, ids}, {seq, sort, column, descending}, {seq, search, text}, {seq, model}, {seq, pin, item}, {seq, viewport, from, count}, {seq, resize: {width, height}} (tailles en attente fusionnées),
// {seq, heights: {cible: px}} (hauteurs rendues ; en attente, fusionnées), {confirmed, value} (réponse à Confirm, hors file).
// Descendant : {ack, busy, error?, app?, theme?, focus?, effects?, screen?, rows?, selected?, props?} ; {busy: true} pendant une
// action lente ; {confirm: {id, message, title, subtitle, confirmButton, cancelButton}}, l'action suspendue jusqu'à la réponse.
// Timers sur l'horloge réelle : réveil à leur prochaine échéance
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.PowerFx.Types;
using PpCanvas.Execution;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Hosting;

sealed class DevSession
{
    // Délai au-delà duquel l'UI est prévenue d'une action en cours
    static readonly TimeSpan BusyAfter = TimeSpan.FromMilliseconds(150);
    // Délai au-delà duquel une action est signalée dans le journal
    const long SlowActionMs = 500;

    readonly CanvasApp _app;
    readonly Runtime _runtime;
    readonly Func<string, Task> _send;
    readonly SemaphoreSlim _sending = new(1, 1);
    readonly LinkedList<JsonObject> _pending = new();
    readonly SemaphoreSlim _signal = new(0);
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly List<Publication> _batches = [];
    // Pannes du moteur déjà journalisées
    int _faults;

    // culture : locale de l'app, celle du navigateur
    public DevSession(AppTypes types, RunContext context, Func<string, Task> send, CultureInfo? culture = null)
    {
        _app = types.App;
        _send = send;
        _runtime = new Runtime(types, context)
        {
            Culture = culture ?? Runtime.DefaultCulture, Clock = () => _clock.Elapsed.TotalMilliseconds, OnUpdate = _batches.Add,
            Confirm = AskAsync,
        };
    }

    // Confirm : la question part tout de suite (l'action est suspendue), la réponse arrive hors de la file (Receive)
    readonly ConcurrentDictionary<int, TaskCompletionSource<bool>> _questions = new();
    int _lastQuestion;

    async Task<bool> AskAsync(Confirmation question)
    {
        var id = Interlocked.Increment(ref _lastQuestion);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _questions[id] = answer;
        await SendAsync(new JsonObject
        {
            ["confirm"] = new JsonObject
            {
                ["id"] = id, ["message"] = question.Message, ["title"] = question.Title, ["subtitle"] = question.Subtitle,
                ["confirmButton"] = question.ConfirmButton, ["cancelButton"] = question.CancelButton,
            },
        });
        return await answer.Task;
    }

    // Message de l'UI, mis en file ; une saisie qui suit une saisie en attente de la même cible la remplace.
    // Un resize qui suit un resize en attente le remplace : une taille est un état, seule la dernière compte. Des hauteurs qui
    // suivent des hauteurs en attente s'y ajoutent (la dernière par cible)
    public void Receive(string text)
    {
        JsonObject message;
        try
        {
            if (JsonNode.Parse(text) is not JsonObject parsed) return;
            message = parsed;
        }
        catch (JsonException e)
        {
            Log.Warn($"message illisible ignoré : {e.Message}");
            return;
        }
        // Données de SaveData gardées par le navigateur, premier message de l'UI : la session les attend pour démarrer
        if (message["storage"] is JsonObject storage)
        {
            _storage.TrySetResult(storage);
            return;
        }
        // Réponse à Confirm : l'action qui l'attend tient la file, elle ne peut pas y passer
        if (message["confirmed"] is { } confirmed)
        {
            if (confirmed.GetValueKind() == JsonValueKind.Number && _questions.TryRemove(confirmed.GetValue<int>(), out var answer))
                answer.TrySetResult(message["value"]?.GetValueKind() == JsonValueKind.True);
            return;
        }
        lock (_pending)
        {
            if (message["heights"] is JsonObject heights && _pending.Last?.Value["heights"] is JsonObject waiting)
            {
                foreach (var (target, height) in heights.ToList())
                {
                    heights.Remove(target);
                    waiting[target] = height;
                }
                _pending.Last.Value["seq"] = message["seq"]?.DeepClone();
                return;
            }
            if (message["input"] is { } input && _pending.Last?.Value["input"]?.GetValue<string>() == input.GetValue<string>())
            {
                _pending.RemoveLast();
                _pending.AddLast(message);
                return;
            }
            if (message["resize"] is not null && _pending.Last?.Value["resize"] is not null)
            {
                _pending.RemoveLast();
                _pending.AddLast(message);
                return;
            }
            _pending.AddLast(message);
        }
        _signal.Release();
    }

    public async Task RunAsync(CancellationToken cancel)
    {
        // Session fermée pendant une question : l'action reprend avec une réponse négative
        using var closing = cancel.Register(() => { foreach (var q in _questions.Values) q.TrySetResult(false); });
        try { await LoopAsync(cancel); }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            // La session meurt mais l'UI doit le savoir : sinon le WebSocket se tait sans trace
            Log.Error($"session {_app.Layout.Name} : {e.Message}");
            try { await SendAsync(new JsonObject { ["busy"] = false, ["error"] = $"runtime : {e.Message}" }); }
            catch (Exception) { }
        }
    }

    readonly TaskCompletionSource<JsonObject> _storage = new(TaskCreationOptions.RunContinuationsAsynchronously);

    async Task LoopAsync(CancellationToken cancel)
    {
        // LoadData dans App.OnStart lit ce que le navigateur a gardé : rien ne démarre sans lui
        var storage = await _storage.Task.WaitAsync(cancel);
        _runtime.Restore(storage.ToDictionary(s => s.Key, s => (Func<RecordType, List<RecordValue>>)(type =>
            JsonValues.FromJson(s.Value, type.ToTable()) is TableValue rows ? [.. rows.Rows.Where(r => r.IsValue).Select(r => r.Value)] : [])));
        var start = _clock.ElapsedMilliseconds;
        var error = await _runtime.StartAsync();
        await _runtime.AdvanceTimersAsync();
        await FlushAsync(0, error);
        var startup = _clock.ElapsedMilliseconds - start;
        if (error != null) Log.Error($"runtime démarré avec erreur ({startup} ms) : {error}");
        else Log.Info($"runtime démarré : {_app.Layout.Name ?? "app"} en {startup} ms ({_runtime.Evaluations} évaluations)");
        while (!cancel.IsCancellationRequested)
        {
            var wait = _runtime.NextTimerWake is { } end
                ? TimeSpan.FromMilliseconds(Math.Max(0, end - _clock.Elapsed.TotalMilliseconds))
                : Timeout.InfiniteTimeSpan;
            if (!await _signal.WaitAsync(wait, cancel))
            {
                var tick = _clock.ElapsedMilliseconds;
                await _runtime.AdvanceTimersAsync();
                if (_clock.ElapsedMilliseconds - tick > SlowActionMs) Log.Warn($"timers lents : {_clock.ElapsedMilliseconds - tick} ms");
                await FlushAsync(null, null);
                continue;
            }
            JsonObject message;
            lock (_pending)
            {
                message = _pending.First!.Value;
                _pending.RemoveFirst();
            }
            using var slow = new CancellationTokenSource();
            var busy = Task.Delay(BusyAfter, slow.Token)
                .ContinueWith(t => t.IsCanceled ? Task.CompletedTask : SendAsync(new JsonObject { ["busy"] = true }), TaskScheduler.Default).Unwrap();
            var before = _clock.ElapsedMilliseconds;
            var evals = _runtime.Evaluations;
            error = await HandleAsync(message);
            await _runtime.AdvanceTimersAsync();
            var elapsed = _clock.ElapsedMilliseconds - before;
            if (error != null) Log.Warn($"action {Kind(message)} : {error}");
            else if (elapsed > SlowActionMs) Log.Warn($"action lente : {Kind(message)} en {elapsed} ms ({_runtime.Evaluations - evals} évaluations)");
            slow.Cancel();
            await busy;
            await FlushAsync(message["seq"]?.GetValue<long>() ?? 0, error);
        }
    }

    // Description d'une action pour le journal : son genre et sa cible (input, select…)
    static string Kind(JsonObject message)
    {
        var (kind, target) = message.FirstOrDefault();
        return target?.GetValueKind() == JsonValueKind.String ? $"{kind} {target.GetValue<string>()}" : kind ?? "?";
    }

    async Task<string?> HandleAsync(JsonObject message)
    {
        string? Text(string name) => message[name]?.GetValue<string>();
        int Number(string name) => message[name]?.GetValue<int>() ?? 0;
        double? Dim(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number ? node.GetValue<double>() : null;
        if (Text("input") is { } input) return await _runtime.InputAsync(input, JsonValues.FromJson(message["value"]));
        if (Text("change") is { } change) return await _runtime.ChangeAsync(change);
        if (Text("files") is { } files)
            return await _runtime.FilesAsync(files, message["items"] is JsonArray items
                ? [.. items.OfType<JsonObject>().Select(i => (i["name"]?.GetValue<string>() ?? "", i["value"]?.GetValue<string>() ?? ""))] : []);
        if (Text("stream") is { } stream)
            return await _runtime.StreamAsync(stream, Text("value") ?? "", message["devices"] is JsonArray devices
                ? [.. devices.OfType<JsonObject>().Select(d => (d["name"]?.GetValue<string>() ?? "", d["id"]?.GetValue<string>() ?? ""))] : null);
        if (Text("scan") is { } scan)
            return await _runtime.ScanAsync(scan, message["codes"] is JsonArray codes
                ? [.. codes.OfType<JsonObject>().Select(c => (c["value"]?.GetValue<string>() ?? "", c["type"]?.GetValue<string>() ?? ""))] : []);
        if (Text("navigate") is { } navigate) return await _runtime.NavigateAsync(navigate);
        if (Text("record") is { } record) return await _runtime.RecordAsync(record, Text("audio"));
        if (Text("locate") is { } locate && message["values"] is JsonObject located)
            return await _runtime.LocateAsync(locate, located.ToDictionary(p => p.Key, p => JsonValues.FromJson(p.Value)));
        if (Text("select") is { } select) return await _runtime.SelectAsync(select);
        if (Text("playback") is { } playback)
            return await _runtime.PlaybackAsync(playback, message["time"]?.GetValue<double>() ?? 0, message["duration"]?.GetValue<double>() ?? 0,
                message["paused"]?.GetValue<bool>() ?? true, Enum.TryParse<Runtime.PlaybackEvent>(Text("event"), out var happened) ? happened : null);
        if (Text("pdf") is { } pdf)
            return await _runtime.PdfAsync(pdf, message["pages"]?.GetValue<double>() ?? 0, Text("error"),
                Dim(message["page"]), Dim(message["zoom"]), message["state"]?.GetValue<bool>() ?? false);
        if (Text("chart") is { } chart) return await _runtime.ChartAsync(chart, Number("item"), Number("series"));
        if (Text("model") is { } model) return await _runtime.ModelAsync(model);
        if (Text("pin") is { } pin && Dim(message["item"]) is { } at) return await _runtime.PinAsync(pin, (int)at);
        if (Text("pick") is { } pick)
            return await _runtime.PickAsync(pick, message["ids"] is JsonArray ids ? [.. ids.Select(id => id?.GetValue<string>() ?? "")] : []);
        if (Text("sort") is { } sort)
            return await _runtime.SortAsync(sort, Text("column"), message["descending"]?.GetValue<bool>() ?? false);
        if (Text("search") is { } search) return await _runtime.SearchAsync(search, Text("text") ?? "");
        if (message["resize"] is JsonObject size && Dim(size["width"]) is { } width && Dim(size["height"]) is { } height)
        {
            await _runtime.ResizeAsync(width, height);
            return null;
        }
        if (message["heights"] is JsonObject heights)
            return await _runtime.MeasureAsync(heights.Where(h => Dim(h.Value) != null).ToDictionary(h => h.Key, h => Dim(h.Value)!.Value, StringComparer.Ordinal));
        if (Text("viewport") is not { } viewport) return T($"message inconnu");
        await _runtime.ViewportAsync(viewport, Number("from"), Number("count"));
        return null;
    }

    // Lots publiés depuis le dernier envoi, fusionnés en un message ; ack : événement traité (null : réveil d'un timer, rien
    // d'envoyé si rien n'a changé)
    async Task FlushAsync(long? ack, string? error)
    {
        for (; _faults < _runtime.Faults.Count; _faults++) Log.Error($"panne du moteur : {_runtime.Faults[_faults]}");
        var batches = _batches.ToList();
        _batches.Clear();
        // Effets de toutes les actions, dans l'ordre, même avant un nouvel écran : ils ont eu lieu
        var effects = new JsonArray([.. batches.SelectMany(b => b.Effects ?? []).Select(Effect)]);
        // Nouvel écran : ce qui le précède ne compte plus
        if (batches.FindLastIndex(b => b.Screen != null) is var last and > 0) batches = batches[last..];
        if (ack == null && batches.Count == 0) return;
        var message = new JsonObject { ["ack"] = ack, ["busy"] = false };
        if (ack == 0) message["app"] = Layout();
        // Thème moderne de l'app : le dernier lot qui en porte un, au démarrage et à chaque changement
        if (batches.FindLastIndex(b => b.Theme != null) is var themeAt and >= 0) message["theme"] = JsonValues.ToJson(batches[themeAt].Theme!);
        // Focus demandé par SetFocus : la dernière cible de la file (une action à la fois)
        if (batches.FindLastIndex(b => b.Focus != null) is var focusAt and >= 0) message["focus"] = batches[focusAt].Focus!;
        if (effects.Count > 0) message["effects"] = effects;
        if (error != null) message["error"] = error;
        if (batches.FirstOrDefault() is { Screen: { } screen } first)
        {
            message["screen"] = Screen(screen);
            if (first.Transition != null) message["transition"] = first.Transition;
        }
        JsonObject Merge(Func<Publication, IEnumerable<(string Key, JsonNode? Value)>> part)
        {
            var merged = new JsonObject();
            foreach (var (key, value) in batches.SelectMany(part)) merged[key] = value;
            return merged;
        }
        static JsonNode? Ids(string[] ids) => new JsonArray([.. ids.Select(id => (JsonNode)id)]);
        var rows = Merge(b => b.Rows.Select(r => (r.Key, Ids(r.Value))));
        var selected = Merge(b => b.Selected.Select(s => (s.Key, Ids(s.Value))));
        var texts = Merge(b => b.Texts.Select(t => (t.Key, (JsonNode?)new JsonArray([.. t.Value.Select(x => (JsonNode)x)]))));
        var props = Merge(b => b.Props.Select(p => (p.Key, JsonValues.ToJson(p.Value))));
        if (rows.Count > 0) message["rows"] = rows;
        if (selected.Count > 0) message["selected"] = selected;
        if (texts.Count > 0) message["texts"] = texts;
        if (props.Count > 0) message["props"] = props;
        await SendAsync(message);
    }

    // {kind, value?, replace?, data?, type?, timeout?} : ce que l'UI joue sur le navigateur ; data : lignes de SaveData, relues
    // par Restore ; type, timeout : bandeau de Notify
    static JsonNode Effect(Effect effect)
    {
        var node = new JsonObject { ["kind"] = effect.Kind };
        if (effect.Value != null) node["value"] = effect.Value;
        if (effect.Replace) node["replace"] = true;
        if (effect.Data != null) node["data"] = JsonValues.ToJson(effect.Data, 8);
        if (effect.Type != null) node["type"] = effect.Type;
        if (effect.Timeout is { } timeout) node["timeout"] = timeout;
        if (effect.Once) node["once"] = true;
        return node;
    }

    // Réglages d'affichage de l'app, au démarrage (et la liste de ses écrans, pour le panneau de l'hôte) : mode (Fixed : le canvas de conception est mis à l'échelle ; Responsive : ses
    // dimensions suivent la sous-fenêtre de l'hôte, message resize), dimensions de conception, ratio, barre de statut et nom
    JsonObject Layout()
    {
        var layout = new JsonObject
        {
            ["mode"] = _app.Layout.Responsive ? "Responsive" : "Fixed",
            ["width"] = _app.Layout.Width,
            ["height"] = _app.Layout.Height,
            ["maintainAspectRatio"] = _app.Layout.MaintainAspectRatio,
            ["showStatusBar"] = _app.Layout.ShowStatusBar,
        };
        if (_app.Layout.Name is { } name) layout["name"] = name;
        layout["screens"] = new JsonArray([.. _app.Screens.Select(s => (JsonNode)s)]);
        return layout;
    }

    // Arbre statique d'un écran : ses éléments (nom, type, parent, composant, variante, MetadataKey des cartes générées), et les
    // définitions des composants qu'il utilise
    JsonObject Screen(string name)
    {
        static JsonArray Elements(IEnumerable<Element> elements) => [.. elements.Select(e =>
        {
            var element = new JsonObject { ["name"] = e.Name, ["control"] = e.Control, ["parent"] = e.Parent, ["component"] = e.Component };
            if (e.Variant is { } variant) element["variant"] = variant;
            if (e.MetadataKey is { } metadataKey) element["metadataKey"] = metadataKey;
            return element;
        })];
        var elements = _app.Elements.Where(e => e.Screen == name).ToList();
        var components = new JsonObject();
        foreach (var def in elements.Select(e => e.Component).OfType<string>().Distinct())
            components[def] = Elements(_app.Elements.Where(e => e.Screen == def && e.Kind == ElementKind.Control));
        return new JsonObject { ["name"] = name, ["elements"] = Elements(elements), ["components"] = components };
    }

    async Task SendAsync(JsonObject message)
    {
        await _sending.WaitAsync();
        try { await _send(message.ToJsonString()); }
        finally { _sending.Release(); }
    }
}
