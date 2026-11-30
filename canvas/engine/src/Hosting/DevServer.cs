// Runtime de dev : serveur local (Kestrel) qui sert le front construit sur GET / et ses ressources (WebAssets,
// embarqué dans l'assembly), les apps ouvertes depuis la page (AppRegistry : GET/POST /app, GET /fs pour les choisir),
// une session par WebSocket sur /ws/<id> (DevSession), les médias d'une app sur /media/<id>/<nom> et les images de ses
// tables (colonne image Dataverse) sur /image/<id>/<table>/<clé>/<colonne>.
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Model;

namespace PpCanvas.Hosting;

static class DevServer
{
    public static async Task RunAsync(AppRegistry registry, int port, int? frontPort = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls($"http://localhost:{port}");
        // Dépôts (.msapp, fichiers joints) : la limite est Upload.MaxBytes, pas les 30 Mo par défaut de Kestrel
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = Upload.MaxBytes);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var web = builder.Build();
        web.UseWebSockets();
        // Une page d'un autre site ne doit pas piloter le runtime local : elle n'y parvient pas si l'origine n'est pas
        // la boucle locale (un WebSocket n'est pas soumis à la politique de même origine, et /app fait lire le disque)
        web.Use(async (http, next) =>
        {
            if (!Allowed(http, port, frontPort)) { http.Response.StatusCode = StatusCodes.Status403Forbidden; return; }
            // Origine admise renvoyée : le front de Vite lit en fetch les fichiers servis ici (PDF.js : SamplePdf, /media, /blob)
            if (http.Request.Headers.Origin.ToString() is { Length: > 0 } origin) http.Response.Headers.AccessControlAllowOrigin = origin;
            // Langue des messages de la requête, et de la session pour /ws : celle du navigateur (I18n)
            CultureInfo.CurrentUICulture = Language(http);
            await next();
        });
        web.MapGet("/", (HttpContext http) => ServeIndex(http));
        // Accueil de la page : les apps ouvertes, l'ouverture d'un chemin, le rechargement, et les dossiers du disque
        web.MapGet("/app", () => Json(List(registry)));
        web.MapPost("/app", async Task<IResult> (HttpContext http) => await OpenAsync(http, registry));
        web.MapPost("/app/upload", async Task<IResult> (HttpContext http) => await UploadAsync(http, registry));
        web.MapPost("/app/{id}/reload", async Task<IResult> (HttpContext http, string id) => await ReloadAsync(http, registry, id));
        web.MapDelete("/app/{id}", (string id) => registry.Close(id) ? Results.NoContent() : Results.NotFound());
        web.MapGet("/fs", (HttpContext http) => Browse(http));
        // Ressources du front (assets/… et autres sous-dossiers de dist) : seule la table répond ; plus bas que les routes
        // littérales /app, /fs, /media/{id}/{nom}, /image/{id}/… et /ws, qui gardent la main sur leurs chemins. Pas de fallback SPA :
        // le front n'a pas de routage client, / suffit.
        web.MapGet("/{**path}", (HttpContext http) => ServeAsset(http));
        web.MapGet("/media/{id}/{name}", (HttpContext http, string id, string name) =>
            registry.Find(id) is { } entry && Find(entry.App, name) is { } media
                ? Untrusted(http, Results.File(media.Content!, media.ContentType, enableRangeProcessing: true)) : Results.NotFound());
        web.MapGet("/image/{id}/{source}/{key}/{column}", async Task<IResult> (string id, string source, string key, string column, string? size) =>
            registry.Find(id) is { } entry && await ImageAsync(entry, source, key, column, size == "full") is { } image
                ? Results.File(image, ImageInfo.Mime(image)) : Results.NotFound());
        // Fichier déposé dans l'app (AddMedia, Attachments) : octets bruts, nom dans X-File-Name ; réponse : son URI appres://
        web.MapPost("/blob/{id}", async Task<IResult> (HttpContext http, string id) => await BlobAsync(http, registry.Find(id)));
        web.MapGet("/blob/{id}/{n:int}", (HttpContext http, string id, int n) => BlobFile(http, registry.Find(id), n));
        // Sans id : la seule app ouverte, comme /ws
        web.MapPost("/blob", async Task<IResult> (HttpContext http) => await BlobAsync(http, registry.Sole));
        web.MapGet("/blob/{n:int}", (HttpContext http, int n) => BlobFile(http, registry.Sole, n));
        web.Map("/ws/{id}", async (HttpContext http, string id) => await ConnectAsync(http, registry.Find(id)));
        // /ws sans id : la seule app ouverte (dev <app>, bouts d'essai) ; à zéro ou plusieurs, l'id est requis
        web.Map("/ws", async http => await ConnectAsync(http, registry.Sole));
        Console.WriteLine(T($"pp-canvas-runtime dev : http://localhost:{port} (Ctrl+C pour arrêter)"));
        foreach (var entry in registry.Entries) Console.WriteLine($"  app : {entry.Path}");
        if (registry.Entries.Count == 0) Console.WriteLine(T($"  aucune app : la page propose d'en ouvrir une"));
        if (!WebAssets.HasFront) Console.WriteLine(T($"  front non embarqué : lancer « npm install && npm run build » dans frontend/react, puis recompiler"));
        // Navigateur ouvert sur la page quand le serveur écoute — pas en front à chaud, où c'est Vite qui tient la page
        if (frontPort == null) web.Lifetime.ApplicationStarted.Register(() => OpenBrowser($"http://localhost:{port}"));
        await web.RunAsync();
    }

    // Premier port libre à partir de celui demandé, sur les deux boucles comme UseUrls("localhost") : une sonde sur chaque
    // adresse qui échoue (déjà liée) passe au suivant. Une famille absente de la machine (IPv6 désactivé) ne compte pas.
    internal static int FreePort(int from)
    {
        for (var port = from; port <= 65535; port++)
            if (IsFree(port)) return port;
        throw new InvalidDataException(T($"aucun port libre à partir de {from}"));
    }

    static bool IsFree(int port)
    {
        foreach (var address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
        {
            try
            {
                var probe = new TcpListener(address, port);
                probe.Start();
                probe.Stop();
            }
            catch (SocketException e) when (e.SocketErrorCode is SocketError.AddressFamilyNotSupported or SocketError.ProtocolNotSupported) { }
            catch (SocketException) { return false; }
        }
        return true;
    }

    // Navigateur par défaut (ShellExecute sous Windows, `open`/`xdg-open` ailleurs). Un échec ne doit pas arrêter le
    // serveur : l'URL est déjà imprimée au-dessus.
    static void OpenBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            Log.Warn($"navigateur non ouvert : {e.Message}");
        }
    }

    // Locale de la requête et de la session (messages, Language(), Text(), Calendar) : la première langue de Accept-Language
    // (par qualité décroissante), fr-FR ou en-US (I18n.Of) ; sans en-tête, ou « * » : celle du terminal. Le front applique la
    // même règle à navigator.language.
    internal static CultureInfo Language(HttpContext http) => I18n.Of(Preferred(http) ?? Terminal.Name);

    static string? Preferred(HttpContext http) =>
        http.Request.GetTypedHeaders().AcceptLanguage.OrderByDescending(l => l.Quality ?? 1)
            .Select(l => l.Value.Value).FirstOrDefault(l => l is { Length: > 0 } and not "*");

    // Origine admise : la page servie ici, ou le front de développement (--front-port : Vite). Pas d'Origin : ce n'est pas
    // un navigateur (curl, bout d'essai). Host hors boucle locale : DNS rebinding, refusé.
    internal static bool Allowed(HttpContext http, int port, int? frontPort = null)
    {
        if (http.Request.Host.Host is not ("localhost" or "127.0.0.1" or "::1" or "[::1]")) return false;
        var origin = http.Request.Headers.Origin.ToString();
        return origin.Length == 0
            || (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback && (uri.Port == port || uri.Port == frontPort));
    }

    // GET / : la page du front embarqué (à la même origine que l'HTTP de l'hôte et que /ws), sinon une page d'une
    // ligne qui dit quoi construire
    static async Task ServeIndex(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store"; // la page de garde suit toujours le binaire
        if (WebAssets.Index is { } index) { await Write(http, index); return; }
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(T($"<pre>pp-canvas-runtime dev : front non embarqué. Lancer « cd frontend/react && npm install && npm run build », puis recompiler. L'hôte répond sur /app et /fs, le WebSocket sur /ws/&lt;id&gt;.</pre>"));
    }

    // GET <chemin> : une ressource du front, par son chemin exact dans la table (octets bruts, nom hashe donc cache immuable) ; inconnu : 404
    static async Task ServeAsset(HttpContext http)
    {
        var path = http.Request.Path.Value!.TrimStart('/');
        if (WebAssets.Find(path) is not { } asset) { http.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        http.Response.Headers.CacheControl = "no-cache"; // noms stables : le navigateur revalide à chaque page
        // Range : un <audio>/<video> ne se positionne (currentTime) que sur une ressource servie par plages
        await Results.Bytes(asset.Content, asset.ContentType, enableRangeProcessing: true).ExecuteAsync(http);
    }

    static async Task Write(HttpContext http, WebAssets.Asset asset)
    {
        http.Response.ContentType = asset.ContentType;
        await http.Response.Body.WriteAsync(asset.Content);
    }

    // Les apps ouvertes, pour l'accueil de la page : l'id à passer à /ws/<id>, le nom et le chemin
    static JsonArray List(AppRegistry registry) => [.. registry.Entries.Select(entry => Describe(entry))];

    static JsonObject Describe(AppRegistry.Entry entry) => new()
    {
        ["id"] = entry.Id,
        ["name"] = entry.Name,
        ["path"] = entry.Path,
        ["loaded"] = entry.Opened.ToString("O"),
    };

    // POST /app {"path": …} : charge l'app de ce chemin (ou retrouve celle déjà chargée) ; 400 et le message du moteur
    // si ce n'est pas une app, si le YAML est invalide, si le dossier est illisible
    static async Task<IResult> OpenAsync(HttpContext http, AppRegistry registry)
    {
        if (await Body(http) is not { } body || string.IsNullOrWhiteSpace(body)) return Fail(T($"path : le chemin d'une app est attendu"));
        try { return Json(Describe(await registry.OpenAsync(body))); }
        catch (Exception e) when (LoadFailure(e)) { return Fail(e.Message); }
    }

    // POST /app/upload : .msapp ou .zip d'export en octets bruts, nom dans X-File-Name (encodé). L'archive est posée
    // dans le cache d'empreinte (Upload) puis chargée comme n'importe quel chemin : redéposer le même fichier = la
    // même app ; le zip suit sa voie à lui (le .msapp unique dessous est extrait).
    static IResult BlobFile(HttpContext http, AppRegistry.Entry? entry, int n) =>
        entry?.Blobs.Find(n) is { } blob ? Untrusted(http, Results.File(blob.Content, blob.ContentType)) : Results.NotFound();

    // Contenu venu de l'app ou du client (SVG, HTML, type déclaré par l'envoyeur), servi à l'origine du runtime : type pris tel
    // quel et aucun script exécuté s'il est ouvert directement (pas de sandbox : elle bloquerait la visionneuse PDF)
    static IResult Untrusted(HttpContext http, IResult file)
    {
        http.Response.Headers.XContentTypeOptions = "nosniff";
        http.Response.Headers.ContentSecurityPolicy = "script-src 'none'";
        return file;
    }

    // Fichier déposé : rangé avec l'app (Blobs), au plus Upload.MaxBytes, et Blobs.MaxTotalBytes pour l'ensemble de l'app ;
    // le contrôle borne lui-même (MaxAttachmentSize)
    static async Task<IResult> BlobAsync(HttpContext http, AppRegistry.Entry? entry)
    {
        if (entry == null) return Results.NotFound();
        if (http.Request.ContentLength is null or > Upload.MaxBytes) return TooLarge();
        var name = Uri.UnescapeDataString(http.Request.Headers["X-File-Name"].ToString());
        using var bytes = new MemoryStream();
        await http.Request.Body.CopyToAsync(bytes);
        var type = http.Request.ContentType is { Length: > 0 } t ? t : "application/octet-stream";
        return entry.Blobs.Add(name, type, bytes.ToArray()) is { } uri
            ? Json(new JsonObject { ["uri"] = uri })
            : Results.Json(new JsonObject { ["error"] = T($"fichiers déposés dans l'app : {Blobs.MaxTotalBytes / 1024 / 1024} Mo au plus") }, statusCode: 413);
    }

    static IResult TooLarge() =>
        Results.Json(new JsonObject { ["error"] = T($"fichier trop lourd ou taille inconnue (max {Upload.MaxBytes / 1024 / 1024} Mo)") }, statusCode: 413);

    static async Task<IResult> UploadAsync(HttpContext http, AppRegistry registry)
    {
        var name = Uri.UnescapeDataString(http.Request.Headers["X-File-Name"].ToString());
        if (!name.EndsWith(".msapp", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            return Fail(T($"X-File-Name : un fichier .msapp ou .zip est attendu"));
        if (http.Request.ContentLength is null or > Upload.MaxBytes) return TooLarge();
        try
        {
            using var bytes = new MemoryStream();
            await http.Request.Body.CopyToAsync(bytes);
            return Json(Describe(await registry.OpenAsync(Upload.Stage(bytes.ToArray(), name))));
        }
        catch (Exception e) when (LoadFailure(e) || e is OutOfMemoryException) { return Fail(e.Message); }
    }

    // POST /app/<id>/reload : relit le disque, même id ; les onglets ouverts gardent leur état jusqu'à reconnexion
    static async Task<IResult> ReloadAsync(HttpContext http, AppRegistry registry, string id)
    {
        try
        {
            return await registry.ReloadAsync(id) is { } entry ? Json(Describe(entry)) : Results.NotFound();
        }
        catch (Exception e) when (LoadFailure(e)) { return Fail(e.Message); }
    }

    // GET /fs?path=… : les dossiers de ce chemin (ou les racines), marqués « app » s'ils sont ouvrables —
    // dossier dépaqueté (Src/*.pa.yaml) ou archive .msapp (package vrai)
    static IResult Browse(HttpContext http)
    {
        try
        {
            var listing = Folders.Read(http.Request.Query["path"].ToString());
            return Json(new JsonObject
            {
                ["path"] = listing.Path,
                ["parent"] = listing.Parent,
                ["folders"] = new JsonArray([.. listing.Folders.Select(f => (JsonNode)new JsonObject
                {
                    ["name"] = f.Name, ["path"] = f.Path, ["app"] = f.App, ["package"] = f.Package,
                })]),
            });
        }
        catch (Exception e) when (LoadFailure(e)) { return Fail(e.Message); }
    }

    static bool LoadFailure(Exception e) =>
        e is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or ArgumentException;

    static IResult Fail(string message) => Results.Json(new JsonObject { ["error"] = message }, statusCode: 400);

    static IResult Json(JsonNode node) => Results.Content(node.ToJsonString(), "application/json; charset=utf-8");

    // Le chemin demandé dans le corps JSON ; null si le corps est absent ou illisible
    static async Task<string?> Body(HttpContext http)
    {
        try
        {
            return await JsonNode.ParseAsync(http.Request.Body) is JsonObject body && body["path"]?.GetValue<string>() is { } path ? path : null;
        }
        catch (JsonException) { return null; }
    }

    // URL d'un fichier déposé sur ce serveur : le chemin que sert GET /blob/<id>/<n>
    public static string BlobUrl(int port, string id, int n) => $"http://localhost:{port}/blob/{id}/{n}";

    // Image de remplacement d'une ressource d'exemple du player (« /ctrllib/… ») : le fichier du front au même chemin
    // (frontend/react/public/ctrllib/), servi à la racine ; null si le front n'en a pas
    public static string? SampleUrl(int port, string path) =>
        WebAssets.Find(path.TrimStart('/')) != null ? $"http://localhost:{port}{path}" : null;

    // URL d'un média sur ce serveur : le chemin que sert GET /media/<id>/<nom> (nom encodé)
    public static string MediaUrl(int port, string id, string name) =>
        $"http://localhost:{port}/media/{id}/{Uri.EscapeDataString(name)}";

    // URL d'une image de table sur ce serveur : le chemin que sert GET /image/<id>/<table>/<clé>/<colonne> ; la version la
    // change à chaque modification de l'image (cache du navigateur)
    public static string ImageUrl(int port, string id, ImageLink link) =>
        $"http://localhost:{port}/image/{id}/{Uri.EscapeDataString(link.Source)}/{Uri.EscapeDataString(link.Key)}/{Uri.EscapeDataString(link.Column)}"
        + $"?size={(link.Full ? "full" : "thumbnail")}&v={Uri.EscapeDataString(link.Version)}";

    // Image servie par GET /image/… : demandée au store de la table (Dataverse en direct) ; null : table, ligne ou image inconnue (404)
    static async Task<byte[]?> ImageAsync(AppRegistry.Entry entry, string name, string key, string column, bool full)
    {
        if (entry.App.Data.Sources.FirstOrDefault(s => s.Name == name && s.Columns != null) is not { } source
            || entry.Context.Store?.Invoke(source) is not { } store || !Guid.TryParse(key, out var id)) return null;
        try { return await store.ImageAsync(id, column, full); }
        catch (RejectedException e) { Log.Warn($"image {name}/{key}/{column} : {e.Message}"); return null; }
    }

    // Média servi par GET /media/<id>/<nom> : par nom exact, avec ses octets ; null : inconnu ou sans fichier (404)
    public static Media? Find(CanvasApp app, string name) =>
        app.Media.FirstOrDefault(m => m.Name == name && m.Content != null);

    // Poignée de main WebSocket : app inconnue → 404 avant l'upgrade, pas de session
    static async Task ConnectAsync(HttpContext http, AppRegistry.Entry? entry)
    {
        if (entry == null)
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        if (!http.WebSockets.IsWebSocketRequest)
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        using var socket = await http.WebSockets.AcceptWebSocketAsync();
        Log.Info($"session ouverte : {entry.Name} ({entry.Id})");
        await ServeAsync(socket, entry, Language(http), http.RequestAborted);
        Log.Info($"session fermée : {entry.Name} ({entry.Id})");
    }

    // Messages de l'UI reçus pendant que la session les traite ; fin à la fermeture du WebSocket
    static async Task ServeAsync(WebSocket socket, AppRegistry.Entry entry, CultureInfo culture, CancellationToken aborted)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(aborted);
        var session = new DevSession(entry.Types, entry.Context, text =>
            socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, stop.Token), culture);
        var running = session.RunAsync(stop.Token);
        var buffer = new byte[16 * 1024];
        var message = new MemoryStream();
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var received = await socket.ReceiveAsync(buffer, stop.Token);
                if (received.MessageType == WebSocketMessageType.Close) break;
                message.Write(buffer, 0, received.Count);
                if (!received.EndOfMessage) continue;
                session.Receive(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                message.SetLength(0);
            }
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException) { }
        finally { stop.Cancel(); }
        try { await running; }
        catch (OperationCanceledException) { }
        if (socket.State == WebSocketState.CloseReceived)
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
    }
}
