using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Events;

namespace Application.Features.Notificaciones.Manejadores;

/// <summary>Aviso de seguridad tras restablecer la contraseña (obligatorio).</summary>
public class NotificarContrasenaRestablecida : IManejadorEvento<ContrasenaRestablecida>
{
    private readonly INotificacionService _notificaciones;

    public NotificarContrasenaRestablecida(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    public Task ManejarAsync(ContrasenaRestablecida evento, CancellationToken cancellationToken = default) =>
        _notificaciones.NotificarAsync(new SolicitudNotificacion(
            evento.UsuarioId,
            TiposNotificacion.ContrasenaRestablecida,
            "Tu contraseña cambió",
            "Se restableció la contraseña de tu cuenta y se cerraron tus sesiones. Si no fuiste tú, contáctanos de inmediato.",
            null), cancellationToken);
}
