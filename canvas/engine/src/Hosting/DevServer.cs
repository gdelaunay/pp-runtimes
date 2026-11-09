// Runtime de dev : serveur local (Kestrel), le front construit sur GET / et ses ressources (WebAssets, embarqué dans
// l'assembly), une session par WebSocket sur /ws (DevSession : chaque UI a l'état de son app), et les médias de l'app sur GET /media/<nom>
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PpCanvas.Execution;
using PpCanvas.Model;

namespace PpCanvas.Hosting;

static class DevServer
{
    public static async Task RunAsync(CanvasApp app, RunContext context, int port)
    {
        // L'hôte sert les médias et leur donne une URL ; le moteur ne connaît qu'elle
        context = context with { MediaUrl = name => MediaUrl(port, name) };
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls($"http://localhost:{port}");
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var web = builder.Build();
        web.UseWebSockets();
        web.MapGet("/", (HttpContext http) => ServeIndex(http));
        // Ressources du front (assets/… et autres sous-dossiers de dist) : seule la table répond ; plus bas que les routes
        // littérales /media/{nom} et /ws, qui gardent la main sur leurs chemins. Pas de fallback SPA : le front n'a pas de routage client, / suffit.
        web.MapGet("/{**path}", (HttpContext http) => ServeAsset(http));
        web.MapGet("/media/{name}", (string name) => Find(app, name) is { } media
            ? Results.File(media.Content!, media.ContentType) : Results.NotFound());
        web.Map("/ws", async http =>
        {
            if (!http.WebSockets.IsWebSocketRequest)
            {
                http.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            using var socket = await http.WebSockets.AcceptWebSocketAsync();
            await ServeAsync(socket, app, context, http.RequestAborted);
        });
        Console.WriteLine($"pp-canvas dev : http://localhost:{port} (Ctrl+C pour arrêter)");
        if (!WebAssets.HasFront) Console.WriteLine("  front non embarqué : lancer « npm install && npm run build » dans frontend/react");
        await web.RunAsync();
    }

    // GET / : la page du front embarqué (à la même origine que /ws), sinon une page d'une ligne qui dit quoi construire
    static async Task ServeIndex(HttpContext http)
    {
        http.Response.Headers.CacheControl = "no-store"; // la page de garde suit toujours le binaire
        if (WebAssets.Index is { } index) { await Write(http, index); return; }
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync("<pre>pp-canvas dev : front non embarqué. Lancer « cd frontend/react && npm install && npm run build », puis recompiler. WebSocket sur /ws.</pre>");
    }

    // GET <chemin> : une ressource du front, par son chemin exact dans la table (octets bruts, nom hashe donc cache immuable) ; inconnu : 404
    static async Task ServeAsset(HttpContext http)
    {
        var path = http.Request.Path.Value!.TrimStart('/');
        if (WebAssets.Find(path) is not { } asset) { http.Response.StatusCode = StatusCodes.Status404NotFound; return; }
        http.Response.Headers.CacheControl = "public, max-age=31536000, immutable"; // noms hashes par le build du front
        await Write(http, asset);
    }

    static async Task Write(HttpContext http, WebAssets.Asset asset)
    {
        http.Response.ContentType = asset.ContentType;
        await http.Response.Body.WriteAsync(asset.Content);
    }

    // URL d'un média sur ce serveur : le chemin que sert GET /media/<nom> (nom encodé)
    public static string MediaUrl(int port, string name) => $"http://localhost:{port}/media/{Uri.EscapeDataString(name)}";

    // Média servi par GET /media/<nom> : par nom exact, avec ses octets ; null : inconnu ou sans fichier (404)
    public static Media? Find(CanvasApp app, string name) =>
        app.Media.FirstOrDefault(m => m.Name == name && m.Content != null);

    // Messages de l'UI reçus pendant que la session les traite ; fin à la fermeture du WebSocket
    static async Task ServeAsync(WebSocket socket, CanvasApp app, RunContext context, CancellationToken aborted)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(aborted);
        var session = new DevSession(app, context, text =>
            socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, stop.Token));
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
