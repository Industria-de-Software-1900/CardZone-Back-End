namespace Application.Features.Pagos.Validators;

/// <summary>
/// HU-10.1: comprobante de pago como imagen (JPG, PNG, WebP) o PDF, máximo 5 MB, con extensión,
/// content-type y firma binaria coherentes. Devuelve el mensaje de error o null si es válido.
/// </summary>
public static class ValidadorArchivoComprobante
{
    public const long TamanoMaximoBytes = 5 * 1024 * 1024; // 5 MB
    public const string ContentTypePdf = "application/pdf";

    private static readonly Dictionary<string, string> ContentTypePorExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".pdf"] = ContentTypePdf
    };

    private enum Formato { Desconocido, Jpeg, Png, Webp, Pdf }

    public static string? Validar(Stream? contenido, string nombreArchivo, string contentType, long tamanoBytes)
    {
        if (tamanoBytes <= 0 || contenido is null || !contenido.CanRead)
            return "Debes adjuntar el comprobante.";

        if (tamanoBytes > TamanoMaximoBytes)
            return "El comprobante no puede superar los 5 MB.";

        var extension = Path.GetExtension(nombreArchivo ?? string.Empty);
        if (string.IsNullOrWhiteSpace(extension) || !ContentTypePorExtension.ContainsKey(extension))
            return "Formato no permitido. Usa una imagen JPG, PNG o WebP, o un PDF.";

        if (!ContentTypePorExtension.ContainsValue(contentType ?? string.Empty))
            return "Tipo de contenido no permitido. Usa una imagen JPG, PNG o WebP, o un PDF.";

        var formato = DetectarFormato(contenido);
        if (formato == Formato.Desconocido)
            return "El archivo está dañado o no es una imagen o un PDF válido.";

        var declaradoPdf = string.Equals(contentType, ContentTypePdf, StringComparison.OrdinalIgnoreCase);
        return declaradoPdf == (formato == Formato.Pdf)
            ? null
            : "El contenido del archivo no corresponde al tipo declarado.";
    }

    private static Formato DetectarFormato(Stream stream)
    {
        Span<byte> h = stackalloc byte[12];
        var leidos = 0;
        while (leidos < h.Length)
        {
            var n = stream.Read(h[leidos..]);
            if (n == 0) break;
            leidos += n;
        }

        if (stream.CanSeek)
            stream.Position = 0;

        // PDF: "%PDF-"
        if (leidos >= 5 && h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46 && h[4] == 0x2D)
            return Formato.Pdf;

        if (leidos < 12)
            return Formato.Desconocido;

        // JPEG: FF D8 FF
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
            return Formato.Jpeg;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
            && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            return Formato.Png;

        // WebP: "RIFF" (0..3) + "WEBP" (8..11)
        if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
            && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50)
            return Formato.Webp;

        return Formato.Desconocido;
    }
}
