using Application.Features.Bloqueos.DTOs;

namespace Application.Features.Bloqueos.Interfaces;

public interface IBloqueosReadRepository
{
    /// <summary>Los usuarios que bloqueó, el más reciente primero.</summary>
    Task<IReadOnlyList<UsuarioBloqueadoDto>> ListarAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}
