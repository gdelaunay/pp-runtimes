// Téléchargement d'une image par son URL externe pour le moteur (RunContext.Download) : GET anonyme, comme le player (une image
// externe doit être accessible sans authentification). Échec, délai dépassé ou image trop grosse : null (mesures blank).
namespace PpCanvas.Hosting;

static class ImageDownload
{
    // 30 Mo : la taille maximale d'une image Dataverse
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 30 * 1024 * 1024 };

    public static async Task<byte[]?> FetchAsync(Uri url)
    {
        try
        {
            using var response = await Http.GetAsync(url);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync() : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            // Sans la requête : elle peut porter une signature (SAS, jeton)
            Log.Warn($"image {url.GetLeftPart(UriPartial.Path)} : {e.Message}");
            return null;
        }
    }
}
