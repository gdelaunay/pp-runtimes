// Application web du service, sur une base ouverte ; host : adresse d'écoute, ou serveur de test
using DataWorld.Api;
using DataWorld.Storage;

namespace DataWorld;

static class Server
{
    public static WebApplication Create(Database db, Action<IWebHostBuilder> host)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        host(builder.WebHost);
        var app = builder.Build();
        // Une page d'un autre site ne doit ni lire ni modifier la base : le service n'a pas d'authentification
        app.Use(async (http, next) =>
        {
            if (!Allowed(http.Request)) { http.Response.StatusCode = StatusCodes.Status403Forbidden; return; }
            await next();
        });
        WebApi.Map(app, db);
        return app;
    }

    // Host hors boucle locale : DNS rebinding, refusé. Origin : absent (pas un navigateur : runtime, curl) ou page
    // servie par la boucle locale (front de dev).
    internal static bool Allowed(HttpRequest request)
    {
        if (request.Host.Host is not ("localhost" or "127.0.0.1" or "::1" or "[::1]")) return false;
        var origin = request.Headers.Origin.ToString();
        return origin.Length == 0 || (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback);
    }
}
