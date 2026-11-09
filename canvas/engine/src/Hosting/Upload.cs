// Dépôt d'un .msapp depuis la page : le navigateur ne donne aucun chemin, mais le moteur a le même disque que
// lui — l'archive téléversée en octets est posée dans un cache keyed par l'empreinte SHA-256 du contenu, sous le
// nom d'origine. Redéposer le même fichier retrouve donc la même app (le registre déduplique par chemin), et le
// rechargement relit les mêmes octets. Le nom n'est pas nettoyé deux fois : Path.GetFileName seul.
using System.Security.Cryptography;

namespace PpCanvas.Hosting;

static class Upload
{
    // Garde-fou de taille : un .msapp de dev se compte en mégaoctets ; au-delà, on ne devine pas l'intention
    public const long MaxBytes = 64L * 1024 * 1024;

    // Cache : <temp>/pp-canvas-msapp/<empreinte>/<nom>. Un contenu est immuable par construction.
    public static string Stage(byte[] bytes, string name)
    {
        if (bytes.Length == 0) throw new InvalidDataException("fichier vide");
        var hash = Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();
        var dir = Path.Combine(Path.GetTempPath(), "pp-canvas-msapp", hash);
        var file = Path.Combine(dir, Path.GetFileName(name));
        Directory.CreateDirectory(dir);
        if (!File.Exists(file))
        {
            var tmp = file + $".{Guid.NewGuid():N}.part";
            File.WriteAllBytes(tmp, bytes);
            File.Move(tmp, file, true); // écriture concurrente : le contenu est le même, le dernier qui écrit gagne
        }
        return file;
    }
}
