using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IListarConversaciones
{
    Task<IReadOnlyList<ConversacionDto>> EjecutarAsync(CancellationToken cancellationToken = default);
}
