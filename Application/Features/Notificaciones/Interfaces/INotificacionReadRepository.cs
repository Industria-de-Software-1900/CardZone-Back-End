using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface INotificacionReadRepository
{
    /// <summary>Notificaciones del usuario, más recientes primero.</summary>
    Task<PaginadoResponse<NotificacionDto>> ListarAsync(
        Guid usuarioId,
        ListarNotificacionesQuery query,
        CancellationToken cancellationToken = default);

    Task<int> ContarNoLeidasAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>null si el usuario no existe.</summary>
    Task<DestinatarioNotificacion?> ObtenerDestinatarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}
