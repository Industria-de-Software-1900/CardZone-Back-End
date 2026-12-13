using Application.Common.DTOs;
using Application.Features.Deseos.DTOs;

namespace Application.Features.Deseos.Interfaces;

public interface IListaDeseosReadRepository
{
    /// <summary>Deseos del usuario, del más reciente al más antiguo; omite publicaciones eliminadas.</summary>
    Task<PaginadoResponse<DeseoDto>> ListarAsync(
        Guid usuarioId,
        ListarDeseosQuery query,
        CancellationToken cancellationToken = default);
}
