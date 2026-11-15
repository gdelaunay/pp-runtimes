// Fichiers déposés dans une app ouverte (AddMedia, Attachments), gardés en mémoire le temps du runtime de dev, au plus
// MaxTotalBytes par app. Chacun a l'URI
// du player : appres://blobmanager/<32 hex>/<n>, l'identifiant fixe pour l'app et n croissant à chaque dépôt (relevé : /1,
// puis /2). Len de l'URI : 55 pour n < 10, comme au player.
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace PpCanvas.Hosting;

sealed class Blobs
{
    public sealed record Blob(string Name, string ContentType, byte[] Content);

    const string Scheme = "appres://blobmanager/";
    readonly string _id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    readonly ConcurrentDictionary<int, Blob> _blobs = new();
    int _last;

    // Plafond des fichiers gardés en mémoire pour une app (somme des tailles)
    public const long MaxTotalBytes = 256L * 1024 * 1024;
    long _total;

    // Range un fichier, renvoie son URI ; null si le plafond serait dépassé
    public string? Add(string name, string contentType, byte[] content)
    {
        if (Interlocked.Add(ref _total, content.Length) > MaxTotalBytes)
        {
            Interlocked.Add(ref _total, -content.Length);
            return null;
        }
        var n = Interlocked.Increment(ref _last);
        _blobs[n] = new Blob(name, contentType, content);
        return $"{Scheme}{_id}/{n}";
    }

    public Blob? Find(int n) => _blobs.GetValueOrDefault(n);

    public IEnumerable<int> Numbers => _blobs.Keys;

    // Numéro d'une URI de ce magasin ; null pour une autre valeur
    public int? Number(string uri) =>
        uri.StartsWith(Scheme + _id + "/", StringComparison.Ordinal) && int.TryParse(uri.AsSpan(Scheme.Length + _id.Length + 1), out var n) && _blobs.ContainsKey(n)
            ? n : null;
}
