// Front construit (dist de frontend/react), embarqué dans l'assembly sous web/… par le csproj (comme reference/*.json) :
// une table fermée chemin → octets, étudiée au démarrage. Rien n'est lu du disque ni de l'URL telle quelle : seule la table
// répond, donc aucun chemin traversé. Les séparateurs sont normalisés (au build, %(RecursiveDir) émet '\' sur Windows).
namespace PpCanvas.Hosting;

static class WebAssets
{
    public sealed record Asset(byte[] Content, string ContentType);

    // index.html : la page de garde ; null si le front n'est pas embarqué (dist absent au build)
    public static Asset? Index { get; private set; }

    // front embarqué ? au moins un index.html
    public static bool HasFront => Index != null;

    // chemins des ressources embarquées (hors index.html), pour les tests : aucune dépendance à un nom hashé
    public static IEnumerable<string> Paths => Assets.Keys;

    // autres chemins de dist (assets/…, éventuels sous-dossiers) : par chemin relatif normalisé, en ordre strict
    static readonly Dictionary<string, Asset> Assets = new(StringComparer.Ordinal);

    static WebAssets()
    {
        var asm = typeof(WebAssets).Assembly;
        const string prefix = "web/";
        foreach (var name in asm.GetManifestResourceNames())
        {
            if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var path = name[prefix.Length..].Replace('\\', '/'); // web/assets\x.js -> assets/x.js
            using var stream = asm.GetManifestResourceStream(name)!;
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            var asset = new Asset(bytes, ContentTypeOf(path));
            if (path == "index.html") Index = asset;
            else Assets[path] = asset;
        }
    }

    // Ressource pour un chemin de requête ; null si inconnue (404). Aucune lecture disque : seule la table répond.
    public static Asset? Find(string path) => Assets.GetValueOrDefault(path.Replace('\\', '/'));

    // Type de contenu par extension ; texte brut par défaut (rien d'inconnu ne sort de la table)
    static string ContentTypeOf(string path) => path[(path.LastIndexOf('.') + 1)..] switch
    {
        "html" => "text/html; charset=utf-8",
        "js" or "mjs" => "text/javascript; charset=utf-8",
        "css" => "text/css; charset=utf-8",
        "map" or "json" => "application/json",
        "svg" => "image/svg+xml",
        "png" => "image/png",
        "jpg" or "jpeg" => "image/jpeg",
        "gif" => "image/gif",
        "webp" => "image/webp",
        "ico" => "image/x-icon",
        "woff2" => "font/woff2",
        "woff" => "font/woff",
        "ttf" => "font/ttf",
        // module WebAssembly (lecture des codes-barres) : compilé en flux par le navigateur avec ce type seulement
        "wasm" => "application/wasm",
        "mp3" => "audio/mpeg",
        "mp4" => "video/mp4",
        // modèle 3D et environnement d'éclairage de ViewIn3D (Babylon.js)
        "glb" => "model/gltf-binary",
        "env" => "application/octet-stream",
        "pdf" => "application/pdf",
        _ => "text/plain; charset=utf-8",
    };
}
