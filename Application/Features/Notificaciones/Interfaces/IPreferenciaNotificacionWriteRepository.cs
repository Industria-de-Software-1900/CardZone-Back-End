using Core.Entities;

namespace Application.Features.Notificaciones.Interfaces;

public interface IPreferenciaNotificacionWriteRepository
{
    /// <summary>Filas del usuario con seguimiento.</summary>
    Task<IReadOnlyList<PreferenciaNotificacion>> ObtenerDelUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    void Agregar(PreferenciaNotificacion preferencia);
}
