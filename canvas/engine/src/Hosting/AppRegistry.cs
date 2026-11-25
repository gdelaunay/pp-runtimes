// Apps ouvertes dans le runtime de dev : un id opaque par chemin (il vaut capacité — /ws/<id>, /media/<id>/<nom> et /image/<id>/…
// ne répondent que pour un id donné), une app chargée une fois et partagée par les onglets qui l'ouvrent, chaque
// onglet gardant son propre état (DevSession). Le chargement est celui de la CLI (Apps.LoadAsync) : mêmes options,
// mêmes erreurs.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using PpCanvas.Execution;
using PpCanvas.Model;
using PpCanvas.Typing;

namespace PpCanvas.Hosting;

sealed class AppRegistry(AppOptions options, Func<string, string, string> mediaUrl, Func<string, ImageLink, string> imageUrl, Func<string, int, string> blobUrl, Func<string, string?>? sampleUrl = null)
{
    // Une app ouverte : son id, le chemin d'où elle vient, ce que le moteur en a fait, et l'heure d'ouverture.
    // Context : celui du chargement, avec l'URL des médias, des images et des fichiers déposés de cette app (RunContext.MediaUrl,
    // ImageUrl, Blob, portées par l'id), les images de remplacement des ressources d'exemple (SampleUrl) et le téléchargement
    // des images externes (Download).
    // Name : le nom d'affichage de l'archive (Properties.json), sinon le nom du dossier.
    // Blobs : les fichiers déposés (AddMedia, Attachments), gardés au rechargement.
    // Types : typés une fois au chargement, partagés par les sessions.
    public sealed record Entry(string Id, string Path, CanvasApp App, AppTypes Types, RunContext Context, DateTime Opened, string Name, Blobs Blobs);

    readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    // Chemin résolu → id : ouvrir deux fois le même chemin ne recharge pas
    readonly ConcurrentDictionary<string, string> _ids = new(StringComparer.OrdinalIgnoreCase);
    // Un chargement à la fois : le moteur lit le disque et type toutes les formules, deux ouvertures simultanées du
    // même chemin ne doivent pas le faire deux fois
    readonly SemaphoreSlim _loading = new(1, 1);

    public IReadOnlyList<Entry> Entries => [.. _entries.Values.OrderBy(e => e.Opened)];

    public Entry? Find(string id) => _entries.GetValueOrDefault(id);

    // L'app d'une URL sans id (/ws) : la seule ouverte ; aucune ou plusieurs → null (400, l'id est requis)
    public Entry? Sole => _entries.Count == 1 ? _entries.Values.First() : null;

    // Ouvre un chemin : l'app déjà chargée pour ce chemin, sinon son chargement. Erreur de chargement : l'exception
    // d'Apps.LoadAsync, que la route traduit en 400 avec son message.
    public async Task<Entry> OpenAsync(string path)
    {
        var full = Path.GetFullPath(path);
        await _loading.WaitAsync();
        try
        {
            if (_ids.TryGetValue(full, out var known) && _entries.TryGetValue(known, out var loaded)) return loaded;
            var watch = Stopwatch.StartNew();
            var entry = Register(full, await Apps.LoadAsync(full, options));
            Log.Info($"app chargée : {entry.Name} — {entry.App.Elements.Count} éléments, {entry.App.Screens.Count} écrans ({watch.ElapsedMilliseconds} ms)");
            return entry;
        }
        finally { _loading.Release(); }
    }

    // Relit le disque et remplace l'app chargée, sous le même id : les onglets ouverts gardent leur état jusqu'à ce
    // qu'ils se reconnectent, les nouveaux partent des sources du moment.
    public async Task<Entry?> ReloadAsync(string id)
    {
        if (!_entries.TryGetValue(id, out var entry)) return null;
        await _loading.WaitAsync();
        try
        {
            var watch = Stopwatch.StartNew();
            var reloaded = Register(entry.Path, await Apps.LoadAsync(entry.Path, options));
            Log.Info($"app rechargée : {reloaded.Name} ({watch.ElapsedMilliseconds} ms)");
            return reloaded;
        }
        finally { _loading.Release(); }
    }

    public bool Close(string id)
    {
        if (!_entries.TryRemove(id, out var entry)) return false;
        _ids.TryRemove(entry.Path, out _);
        Log.Info($"app fermée : {entry.Name}");
        return true;
    }

    // Range une app chargée sous un id (le sien si elle est déjà ouverte, un id neuf sinon)
    Entry Register(string path, LoadedApp app)
    {
        var id = _ids.TryGetValue(path, out var known) ? known : NewId();
        var blobs = _entries.TryGetValue(id, out var previous) ? previous.Blobs : new Blobs();
        // Par son URI, ou par l'URL déjà donnée (une image publiée relue pour ses mesures)
        (string, string, string, byte[])? Blob(string text) =>
            (blobs.Number(text) ?? blobs.Numbers.Cast<int?>().FirstOrDefault(n => blobUrl(id, n!.Value) == text)) is { } n
                ? (blobUrl(id, n), blobs.Find(n)!.Name, blobs.Find(n)!.ContentType, blobs.Find(n)!.Content) : null;
        var context = app.Context with { MediaUrl = name => mediaUrl(id, name), ImageUrl = link => imageUrl(id, link), Blob = Blob, Download = ImageDownload.FetchAsync, SampleUrl = sampleUrl };
        var entry = new Entry(id, path, app.App, new AppTypes(app.App), context, DateTime.UtcNow, app.App.Layout.Name ?? DisplayName(path), blobs);
        _entries[id] = entry;
        _ids[path] = id;
        return entry;
    }

    // Nom d'affichage : celui de l'archive (Properties.json), sinon le nom du dossier, sans l'extension pour un .msapp
    static string DisplayName(string path) =>
        File.Exists(path) ? Path.GetFileNameWithoutExtension(path) : Path.GetFileName(path);

    static string NewId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
}
