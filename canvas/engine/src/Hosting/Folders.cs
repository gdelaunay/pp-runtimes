// Exploration du disque pour la page (GET /fs) : les dossiers d'un chemin, marqués « app » quand ils
// contiennent Src/*.pa.yaml, et les fichiers .msapp, ouvrables tels quels (Package). Noms et chemins seulement,
// jamais de contenu de fichier — le chargement, lui, passe par POST /app et ne lit que ce qu'AppLoader lit déjà.
namespace PpCanvas.Hosting;

static class Folders
{
    // Dossier ordinaire : App et Package faux. Dossier dépaqueté : App. Archive .msapp : App et Package — un fichier,
    // on n'y descend pas, on l'ouvre.
    public sealed record Folder(string Name, string Path, bool App, bool Package = false);

    // Path null : la liste des racines (les lecteurs, sur Windows). Parent null : on est à une racine.
    public sealed record Listing(string? Path, string? Parent, IReadOnlyList<Folder> Folders);

    public static Listing Read(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return new Listing(null, null, Roots());
        var dir = Path.GetFullPath(path);
        if (!Directory.Exists(dir)) throw new DirectoryNotFoundException(T($"{dir} : dossier introuvable"));
        return new Listing(dir, Parent(dir), Children(dir));
    }

    // Racines accessibles : les lecteurs prêts sur Windows, la racine unique ailleurs
    static IReadOnlyList<Folder> Roots() => OperatingSystem.IsWindows()
        ? [.. DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => new Folder(d.Name.TrimEnd('\\'), d.RootDirectory.FullName, false))]
        : [new Folder("/", "/", false)];

    // Le dossier d'au-dessus, null à une racine (C:\, /) : l'accueil remonte alors aux racines. Une racine ne passe
    // pas par Directory.GetParent : « C: » (sans barre) y est relatif au dossier courant du lecteur.
    static string? Parent(string dir)
    {
        var full = Path.GetFullPath(dir);
        var root = Path.GetPathRoot(full)?.TrimEnd(Separators);
        if (root != null && string.Equals(full.TrimEnd(Separators), root, Comparison)) return null;
        return Directory.GetParent(full)?.FullName;
    }

    static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
    static readonly StringComparison Comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    // Sous-dossiers, .msapp et .zip d'export triés, les ouvrables d'abord ; un .zip n'est listé que s'il est ouvrable
    // (un .msapp dedans) — sinon ce serait tout le contenu des téléchargements ; ce qui est caché et ce qui se dérobe
    // (accès refusé, lien cassé) sont sautés plutôt que de faire échouer tout le listing
    static IReadOnlyList<Folder> Children(string dir)
    {
        var entries = new List<Folder>();
        foreach (var child in Directory.EnumerateDirectories(dir))
        {
            try
            {
                var info = new DirectoryInfo(child);
                if (info.Attributes.HasFlag(FileAttributes.Hidden) || info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                entries.Add(new Folder(info.Name, child, IsApp(child)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        foreach (var file in Directory.EnumerateFiles(dir, "*.msapp"))
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Attributes.HasFlag(FileAttributes.Hidden) || info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                entries.Add(new Folder(info.Name, file, App: true, Package: true));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        foreach (var file in Directory.EnumerateFiles(dir, "*.zip"))
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Attributes.HasFlag(FileAttributes.Hidden) || info.Attributes.HasFlag(FileAttributes.ReparsePoint) || !IsZipApp(file)) continue;
                entries.Add(new Folder(info.Name, file, App: true, Package: true));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return [.. entries.OrderByDescending(f => f.App).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
    }

    // Une app : la règle du chargeur elle-même (Loading/AppLoader.LooksLikeApp) — ce qui est marqué ouvrable s'ouvre
    public static bool IsApp(string dir)
    {
        try
        {
            return PpCanvas.Loading.AppLoader.LooksLikeApp(dir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    // Un zip ouvrable par la page : un seul .msapp sous ses entrées (lecture du répertoire central, pas des octets)
    static bool IsZipApp(string file)
    {
        try
        {
            using var zip = System.IO.Compression.ZipFile.OpenRead(file);
            return zip.Entries.Where(e => e.FullName.Replace('\\', '/').EndsWith(".msapp", StringComparison.OrdinalIgnoreCase))
                .Take(2).ToList().Count == 1;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { return false; }
    }
}
