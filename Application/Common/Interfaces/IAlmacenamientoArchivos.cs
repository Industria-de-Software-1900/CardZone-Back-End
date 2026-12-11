using System;

namespace Application.Common.Interfaces;

public interface IAlmacenamientoArchivos
{
    /// <summary>
    /// Guarda el archivo como {carpetaDestino}/{guid}{extensión de nombreArchivo} y devuelve su URL pública.
    /// </summary>
    Task<string> SubirArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        string carpetaDestino,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Borra el archivo solo si la URL pertenece a este almacenamiento; una URL ajena se ignora.
    /// Es de mejor esfuerzo: un fallo del proveedor se registra y no se propaga.
    /// </summary>
    Task EliminarArchivoAsync(
        string urlArchivo,
        CancellationToken cancellationToken = default);
}
