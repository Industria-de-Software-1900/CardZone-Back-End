using Application.Features.Notificaciones.DTOs;

namespace Application.Features.Notificaciones.Interfaces;

public interface IPreferenciaNotificacionReadRepository
{
    /// <summary>Filas guardadas del usuario (un canal sin fila está activo).</summary>
    Task<IReadOnlyList<PreferenciaGuardada>> ListarAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Canales que el usuario desactivó para un tipo.</summary>
    Task<IReadOnlyList<string>> ListarCanalesDesactivadosAsync(
        Guid usuarioId,
        string tipo,
        CancellationToken cancellationToken = default);
}
