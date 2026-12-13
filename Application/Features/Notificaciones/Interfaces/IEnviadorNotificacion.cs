using Application.Features.Notificaciones.DTOs;
using Core.Entities;

namespace Application.Features.Notificaciones.Interfaces;

/// <summary>
/// Envía una notificación ya guardada por un canal (Strategy). Un canal nuevo, como Push (HU-14.2),
/// es otra implementación registrada en DI sin tocar NotificacionService.
/// </summary>
public interface IEnviadorNotificacion
{
    /// <summary>Uno de CanalesNotificacion.</summary>
    string Canal { get; }

    Task EnviarAsync(
        Notificacion notificacion,
        DestinatarioNotificacion destinatario,
        CancellationToken cancellationToken = default);
}
