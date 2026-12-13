using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

/// <summary>El autor llega explícito: en el hub de SignalR no hay HttpContext por invocación.</summary>
public interface IEnviarMensajeTexto
{
    Task<MensajeDto> EjecutarAsync(
        Guid autorId, Guid conversacionId, EnviarMensajeTextoRequest request, CancellationToken cancellationToken = default);
}
