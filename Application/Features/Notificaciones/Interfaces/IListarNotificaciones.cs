using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IListarNotificaciones
{
    Task<PaginadoResponse<NotificacionDto>> EjecutarAsync(ListarNotificacionesQuery query, CancellationToken cancellationToken = default);
}
