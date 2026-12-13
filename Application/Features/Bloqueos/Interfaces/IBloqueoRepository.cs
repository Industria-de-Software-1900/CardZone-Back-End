using Core.Entities;

namespace Application.Features.Bloqueos.Interfaces;

public interface IBloqueoRepository
{
    /// <summary>Con seguimiento; null si usuarioId no bloqueó a bloqueadoId.</summary>
    Task<Bloqueo?> ObtenerAsync(Guid usuarioId, Guid bloqueadoId, CancellationToken cancellationToken = default);

    /// <summary>true si alguno de los dos bloqueó al otro.</summary>
    Task<bool> ExisteEntreAsync(Guid usuarioA, Guid usuarioB, CancellationToken cancellationToken = default);

    Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    void Agregar(Bloqueo bloqueo);

    void Eliminar(Bloqueo bloqueo);
}
