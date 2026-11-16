// Chargement d'une app pour un hôte : les sources, les données de test et les réponses simulées, ou l'environnement
// demandé en direct. Une seule fonction, pour que la ligne de commande (`test`, `dev <app>`) et la page du runtime de
// dev (Hosting/AppRegistry) ouvrent une app exactement de la même façon.
using Azure.Identity;
using PpCanvas.Data;
using PpCanvas.Execution;
using PpCanvas.Loading;
using PpCanvas.Model;
using PpCanvas.Testing;

namespace PpCanvas;

// Options de la ligne de commande, qui s'appliquent à toute app ouverte par le processus.
// Env : URL Dataverse d'un environnement (tables et connecteurs en direct) ; Dataverse : URL Dataverse où seules les
// tables Dataverse sont lues ; Libraries : dossier des bibliothèques de composants (défaut : <app>/../../libraries).
sealed record AppOptions(string? Env = null, string? Dataverse = null, string? Libraries = null);

// Une app lue depuis un chemin : ses éléments typés et ses tests, le contexte d'exécution venant de ces derniers.
sealed record LoadedApp(CanvasApp App, AppTests Tests)
{
    public RunContext Context => Tests.Context;
}

static class Apps
{
    // Chemin résolu (relatif au dossier courant, comme le veut la CLI) → app chargée. Lève IOException /
    // InvalidDataException / UnauthorizedAccessException : dossier absent, YAML invalide, données de test invalides.
    public static async Task<LoadedApp> LoadAsync(string path, AppOptions options)
    {
        var appDir = Path.GetFullPath(path);
        var app = AppLoader.Load(appDir, options.Libraries != null ? Path.GetFullPath(options.Libraries) : null);
        var tests = TestLoader.Load(appDir, app);
        if (options.Dataverse is { } tables)
        {
            if (!Uri.TryCreate(tables, UriKind.Absolute, out var uri)) throw new InvalidDataException(T($"--dataverse : URL attendue ({tables})"));
            var dataverse = new Dataverse(uri, app.Data);
            tests = tests with { Context = tests.Context with { Store = source => source.Tabular == null ? dataverse.Store(source) : null } };
        }
        if (options.Env is { } url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) throw new InvalidDataException(T($"--env : URL attendue ({url})"));
            var credential = new DefaultAzureCredential();
            var dataverse = new Dataverse(uri, app.Data, credential);
            var connections = app.Data.Connectors.Count > 0 || app.Data.Sources.Any(s => s.Tabular != null)
                ? new Connections(await dataverse.EnvironmentIdAsync(), credential) : null;
            tests = tests with
            {
                Context = tests.Context with
                {
                    Store = source => source.Tabular != null ? new TabularStore(connections!, source) : dataverse.Store(source),
                    Connectors = connections != null ? new ConnectorClient(connections) : tests.Context.Connectors,
                },
            };
        }
        return new LoadedApp(app, tests);
    }
}
