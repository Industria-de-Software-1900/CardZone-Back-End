using System;

namespace Application.Common.Interfaces;

public interface IAlmacenamientoArchivos
{
    Task<string> SubirArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        string carpetaDestino,
        CancellationToken cancellationToken = default);

    Task EliminarArchivoAsync(
        string urlArchivo,
        CancellationToken cancellationToken = default);
}
