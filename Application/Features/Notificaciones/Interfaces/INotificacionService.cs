using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

/// <summary>
/// Guarda la notificación y la envía por los canales activos del usuario. Los avisos obligatorios
/// (pagos y seguridad) van por todos los canales sin mirar las preferencias.
/// </summary>
public interface INotificacionService
{
    Task NotificarAsync(SolicitudNotificacion solicitud, CancellationToken cancellationToken = default);
}
