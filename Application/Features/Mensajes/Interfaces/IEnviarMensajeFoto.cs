using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IEnviarMensajeFoto
{
    Task<MensajeDto> EjecutarAsync(
        Guid conversacionId,
        Stream contenido,
        string nombreArchivo,
        string contentType,
        long tamanoBytes,
        CancellationToken cancellationToken = default);
}
