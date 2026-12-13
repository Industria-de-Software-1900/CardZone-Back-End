using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IObtenerConversacion
{
    Task<ConversacionDto> EjecutarAsync(Guid conversacionId, CancellationToken cancellationToken = default);
}
