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
        WebApi.Map(app, db);
        return app;
    }
}
