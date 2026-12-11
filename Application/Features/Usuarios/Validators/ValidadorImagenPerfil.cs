using Application.Common.Validators;
using Core.Exceptions;

namespace Application.Features.Usuarios.Validators;

public class ValidadorImagenPerfil : IValidadorImagenPerfil
{
    public const long TamanoMaximoBytes = ValidadorArchivoImagen.TamanoMaximoBytes;

    public void Validar(Stream contenido, string nombreArchivo, string contentType, long tamanoBytes)
    {
        var error = ValidadorArchivoImagen.Validar(contenido, nombreArchivo, contentType, tamanoBytes);
        if (error is not null)
            throw new DomainException(error);
    }
}
