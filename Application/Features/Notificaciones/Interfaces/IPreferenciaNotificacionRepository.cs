namespace Application.Features.Notificaciones.Interfaces;

public interface IPreferenciaNotificacionRepository
{
    /// <summary>
    /// True si el canal está activo para ese tipo de notificación: salvo que exista una preferencia
    /// con Activa = false, el canal está activo.
    /// </summary>
    Task<bool> EstaActivoAsync(Guid usuarioId, string tipo, string canal, CancellationToken cancellationToken = default);
}
