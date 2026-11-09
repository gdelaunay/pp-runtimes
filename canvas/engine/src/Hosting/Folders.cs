// Exploration du disque pour l'accueil de la page (GET /fs) : les dossiers d'un chemin, marqués « app » quand ils
// contiennent Src/*.pa.yaml. Noms et chemins seulement, jamais de contenu de fichier — le chargement, lui, passe par
// POST /app et ne lit que ce qu'AppLoader lit déjà.
namespace PpCanvas.Hosting;

static class Folders
{
    public sealed record Folder(string Name, string Path, bool App);

    // Path null : la liste des racines (les lecteurs, sur Windows). Parent null : on est à une racine.
    public sealed record Listing(string? Path, string? Parent, IReadOnlyList<Folder> Folders);

    public static Listing Read(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return new Listing(null, null, Roots());
        var dir = Path.GetFullPath(path);
        if (!Directory.Exists(dir)) throw new DirectoryNotFoundException($"{dir} : dossier introuvable");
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

    // Sous-dossiers triés, les apps d'abord ; les dossiers cachés et ceux qui se dérobent (accès refusé, lien cassé)
    // sont sautés plutôt que de faire échouer tout le listing
    static IReadOnlyList<Folder> Children(string dir)
    {
        var folders = new List<Folder>();
        foreach (var child in Directory.EnumerateDirectories(dir).Order(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var info = new DirectoryInfo(child);
                if (info.Attributes.HasFlag(FileAttributes.Hidden) || info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                folders.Add(new Folder(info.Name, child, IsApp(child)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return [.. folders.OrderByDescending(f => f.App).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
    }

    // Une app dépaquetée : le dossier que lit AppLoader (Src/*.pa.yaml)
    public static bool IsApp(string dir)
    {
        var src = Path.Combine(dir, "Src");
        try
        {
            return Directory.Exists(src) && Directory.EnumerateFiles(src, "*.pa.yaml").Any();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
