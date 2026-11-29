using System;
using Core.Exceptions;

namespace Application.Features.Usuarios.Validators;

public interface IValidadorImagenPerfil
{
    void Validar(Stream contenido, string nombreArchivo, string contentType, long tamanoBytes);
}

