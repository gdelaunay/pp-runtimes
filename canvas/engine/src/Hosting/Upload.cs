// Dépôt d'un .msapp ou d'un .zip d'export depuis la page : la route HTTP poste les octets, la mise en cache par
// empreinte est celle de Loading/Staging — le registre reprend ensuite la voie ordinaire d'un chemin.
using PpCanvas.Loading;

namespace PpCanvas.Hosting;

static class Upload
{
    public const long MaxBytes = Staging.MaxBytes;

    public static string Stage(byte[] bytes, string name) => Staging.Stage(bytes, name);

    public static void Purge() => Staging.Purge();
}
