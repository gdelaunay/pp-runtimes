// Dimensions intrinsèques et orientation EXIF d'une image, lues dans son en-tête (sans décodage complet ni dépendance) :
// PNG, JPEG, GIF, BMP, WebP. Sert aux mesures du contrôle Image (OriginalWidth/Height, EXIFOrientation, Displayed*, Offset*).
// L'orientation EXIF n'est lue que dans le JPEG (APP1 « Exif ») ; un JPEG sans APP1 la vaut 0, les autres formats 1 (relevé
// au player pour PNG et JPEG ; GIF, BMP et WebP supposés comme le PNG).
namespace PpCanvas.Execution;

// Dimensions d'origine (avant orientation EXIF) et orientation EXIF (1 à 8, 1 = neutre, 0 = JPEG sans EXIF). null si le format n'est pas reconnu.
readonly record struct ImageInfo(int Width, int Height, int Exif)
{
    // Orientation EXIF 5 à 8 : l'image est tournée de 90° (ou 270°), largeur et hauteur d'origine échangées
    public bool QuarterTurn => Exif is >= 5 and <= 8;

    public static ImageInfo? Decode(byte[]? bytes)
    {
        if (bytes == null || bytes.Length < 12) return null;
        if (bytes[0] == 0x89 && bytes[1] == 'P' && bytes[2] == 'N' && bytes[3] == 'G') return Png(bytes);
        if (bytes[0] == 0xFF && bytes[1] == 0xD8) return Jpeg(bytes);
        if (bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F') return Gif(bytes);
        if (bytes[0] == 'B' && bytes[1] == 'M') return Bmp(bytes);
        if (bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F' &&
            bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P') return Webp(bytes);
        return null;
    }

    static ImageInfo? Png(byte[] b) =>
        b.Length >= 24 ? new ImageInfo(Be32(b, 16), Be32(b, 20), 1) : null;

    static ImageInfo? Gif(byte[] b) =>
        b.Length >= 10 ? new ImageInfo(Le16(b, 6), Le16(b, 8), 1) : null;

    static ImageInfo? Bmp(byte[] b)
    {
        if (b.Length < 26) return null;
        var height = Le32(b, 22);
        return new ImageInfo(Le32(b, 18), Math.Abs(height), 1); // hauteur négative : bitmap descendant (top-down)
    }

    // WebP : dimensions lues, orientation 0 (relevé au player : webp=0, là où GIF et BMP donnent 1)
    static ImageInfo? Webp(byte[] b)
    {
        if (b.Length < 30) return null;
        var fourcc = System.Text.Encoding.ASCII.GetString(b, 12, 4);
        if (fourcc == "VP8 " && b.Length >= 30)
            return new ImageInfo(Le16(b, 26) & 0x3FFF, Le16(b, 28) & 0x3FFF, 0);
        if (fourcc == "VP8L" && b.Length >= 25)
        {
            var bits = Le32(b, 21);
            return new ImageInfo((bits & 0x3FFF) + 1, ((bits >> 14) & 0x3FFF) + 1, 0);
        }
        if (fourcc == "VP8X" && b.Length >= 30)
            return new ImageInfo(1 + Le24(b, 24), 1 + Le24(b, 27), 0);
        return null;
    }

    // JPEG : marqueurs jusqu'au SOF (dimensions) ; APP1 « Exif » pour l'orientation
    static ImageInfo? Jpeg(byte[] b)
    {
        int width = 0, height = 0, exif = 0;
        var i = 2;
        while (i + 4 < b.Length)
        {
            if (b[i] != 0xFF) { i++; continue; }
            var marker = b[i + 1];
            if (marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7)) { i += 2; continue; }
            if (marker == 0xDA || marker == 0xD9) break; // début du flux compressé / fin
            if (i + 4 > b.Length) break;
            var len = Be16(b, i + 2);
            if (len < 2 || i + 2 + len > b.Length) break;
            var seg = i + 4;
            // SOF0…SOF15 sauf DHT (C4), JPG (C8), DAC (CC) : hauteur puis largeur, 16 bits
            if (marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC) && len >= 7)
            {
                height = Be16(b, seg + 1);
                width = Be16(b, seg + 3);
            }
            if (marker == 0xE1 && len >= 8 && b[seg] == 'E' && b[seg + 1] == 'x' && b[seg + 2] == 'i' && b[seg + 3] == 'f' && b[seg + 4] == 0)
                exif = ExifOrientation(b, seg + 6, len - 6);
            if (width > 0 && height > 0 && exif != 0) break;
            i += 2 + len;
        }
        return width > 0 && height > 0 ? new ImageInfo(width, height, exif) : null;
    }

    // TIFF dans l'APP1 Exif : en-tête (boutisme), IFD0, tag 0x0112 (Orientation)
    static int ExifOrientation(byte[] b, int start, int length)
    {
        if (length < 8 || start + 8 > b.Length) return 1;
        var little = b[start] == 'I' && b[start + 1] == 'I';
        var big = b[start] == 'M' && b[start + 1] == 'M';
        if (!little && !big) return 1;
        int Rd16(int o) => little ? Le16(b, o) : Be16(b, o);
        int Rd32(int o) => little ? Le32(b, o) : Be32(b, o);
        var ifd = start + Rd32(start + 4);
        if (ifd + 2 > b.Length || ifd < start) return 1;
        var count = Rd16(ifd);
        for (var e = 0; e < count; e++)
        {
            var entry = ifd + 2 + e * 12;
            if (entry + 12 > b.Length) break;
            if (Rd16(entry) != 0x0112) continue;
            var value = Rd16(entry + 8);
            return value is >= 1 and <= 8 ? value : 1;
        }
        return 1;
    }

    // Data URI d'octets d'image : type MIME d'après l'en-tête, à défaut jpeg (le format réel est relu au décodage)
    public static string DataUri(byte[] bytes) => $"data:{Mime(bytes)};base64,{Convert.ToBase64String(bytes)}";

    public static string Mime(byte[] b) =>
        b.Length >= 4 && b[0] == 0x89 && b[1] == 'P' ? "image/png"
        : b.Length >= 2 && b[0] == 0xFF && b[1] == 0xD8 ? "image/jpeg"
        : b.Length >= 3 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' ? "image/gif"
        : b.Length >= 2 && b[0] == 'B' && b[1] == 'M' ? "image/bmp"
        : b.Length >= 12 && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' ? "image/webp"
        : "image/jpeg";

    static int Be16(byte[] b, int o) => (b[o] << 8) | b[o + 1];
    static int Le16(byte[] b, int o) => b[o] | (b[o + 1] << 8);
    static int Be32(byte[] b, int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
    static int Le32(byte[] b, int o) => b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24);
    static int Le24(byte[] b, int o) => b[o] | (b[o + 1] << 8) | (b[o + 2] << 16);
}
