using System;
using Core.Exceptions;

namespace Application.Features.Usuarios.Validators;

public class ValidadorImagenPerfil:IValidadorImagenPerfil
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

    public void Validar(Stream contenido, string nombreArchivo, string contentType, long tamanoBytes)
    {
        if (tamanoBytes <= 0 || contenido is null || !contenido.CanRead)
        {
            throw new DomainException("Debes seleccionar una imagen válida.");
        }

        if (tamanoBytes > TamanoMaximoBytes)
        {
            throw new DomainException("La imagen no puede superar los 5 MB.");
        }

        var extension = Path.GetExtension(nombreArchivo);
        if (string.IsNullOrWhiteSpace(extension) || !ExtensionesPermitidas.Contains(extension))
        {
            throw new DomainException("Formato no permitido. Solo se aceptan imágenes JPG, PNG o WebP.");
        }

        if (string.IsNullOrWhiteSpace(contentType) || !ContentTypesPermitidos.Contains(contentType))
        {
            throw new DomainException("Tipo de contenido no permitido. Solo se aceptan imágenes JPG, PNG o WebP.");
        }

        ValidarFirmaBinaria(contenido);
    }

    private static void ValidarFirmaBinaria(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];
        var leidos = stream.Read(header);

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        if (leidos < 12)
        {
            throw new DomainException("El archivo está dañado o no es una imagen válida.");
        }

        // JPEG: FF D8 FF
        bool esJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        bool esPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                  && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

        // WebP: "RIFF" (0..3) + "WEBP" (8..11)
        bool esWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                   && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        if (!esJpeg && !esPng && !esWebp)
        {
            throw new DomainException("El contenido del archivo no corresponde a una imagen JPG, PNG o WebP válida.");
        }
    }
}
