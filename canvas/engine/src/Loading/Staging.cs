// Mise en cache d'octets d'archive : ce que la page dépose (.msapp, .zip d'export) et le .msapp extrait d'un zip
// d'export n'ont pas de chemin durable — la voie ordinaire du registre veut un chemin. Les octets sont posés dans
// <temp>/pp-canvas-msapp/<empreinte>/<nom> : le contenu s'identifie par empreinte SHA-256, il est immuable, donc
// redéposer les mêmes octets retrouve le même chemin, la même app au registre, et un rechargement relit les mêmes
// octets. Le nom est réduit à son dernier segment (Path.GetFileName, les deux séparateurs) : ce qui ressemble à une
// traversée n'est que ce segment.
using System.Security.Cryptography;

namespace PpCanvas.Loading;

static class Staging
{
    // Garde-fou de taille : une archive de dev se compte en mégaoctets ; au-delà, on ne devine pas l'intention
    public const long MaxBytes = 64L * 1024 * 1024;

    static string Root => Path.Combine(Path.GetTempPath(), "pp-canvas-msapp");

    // Vide le cache (démarrage du runtime de dev) ; un fichier encore ouvert ailleurs reste en place
    public static void Purge()
    {
        if (!Directory.Exists(Root)) return;
        foreach (var dir in Directory.EnumerateDirectories(Root))
            try { Directory.Delete(dir, true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static string Stage(byte[] bytes, string name)
    {
        if (bytes.Length == 0) throw new InvalidDataException(T($"fichier vide"));
        var hash = Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();
        var file = Path.Combine(Root, hash, Path.GetFileName(name.Replace('\\', '/')));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file))
        {
            var tmp = file + $".{Guid.NewGuid():N}.part";
            File.WriteAllBytes(tmp, bytes);
            File.Move(tmp, file, true); // écriture concurrente : le contenu est le même, le dernier qui écrit gagne
        }
        return file;
    }
}
