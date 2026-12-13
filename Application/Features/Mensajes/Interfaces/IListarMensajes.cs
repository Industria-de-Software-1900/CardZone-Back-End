using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IListarMensajes
{
    Task<IReadOnlyList<MensajeDto>> EjecutarAsync(
        Guid conversacionId, ListarMensajesQuery query, CancellationToken cancellationToken = default);
}
