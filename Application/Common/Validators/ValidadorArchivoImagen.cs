namespace Application.Common.Validators;

/// <summary>
/// Reglas comunes de un archivo de imagen subido: JPG, PNG o WebP, máximo 5 MB, extensión, content-type
/// y firma binaria coherentes. Devuelve el mensaje de error o null si es válido; quien lo usa decide cómo reportarlo.
/// </summary>
public static class ValidadorArchivoImagen
{
    public const long TamanoMaximoBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> ContentTypesPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    public static string? Validar(Stream? contenido, string nombreArchivo, string contentType, long tamanoBytes)
    {
        if (tamanoBytes <= 0 || contenido is null || !contenido.CanRead)
            return "Debes seleccionar una imagen válida.";

        if (tamanoBytes > TamanoMaximoBytes)
            return "La imagen no puede superar los 5 MB.";

        var extension = Path.GetExtension(nombreArchivo);
        if (string.IsNullOrWhiteSpace(extension) || !ExtensionesPermitidas.Contains(extension))
            return "Formato no permitido. Solo se aceptan imágenes JPG, PNG o WebP.";

        if (string.IsNullOrWhiteSpace(contentType) || !ContentTypesPermitidos.Contains(contentType))
            return "Tipo de contenido no permitido. Solo se aceptan imágenes JPG, PNG o WebP.";

        return ValidarFirmaBinaria(contenido);
    }

    private static string? ValidarFirmaBinaria(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        var leidos = stream.Read(header);

        if (stream.CanSeek)
            stream.Position = 0;

        if (leidos < 12)
            return "El archivo está dañado o no es una imagen válida.";

        // JPEG: FF D8 FF
        var esJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        var esPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                 && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

        // WebP: "RIFF" (0..3) + "WEBP" (8..11)
        var esWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                  && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        return esJpeg || esPng || esWebp
            ? null
            : "El contenido del archivo no corresponde a una imagen JPG, PNG o WebP válida.";
    }
}
