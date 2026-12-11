using CardZone.Contracts.Publicaciones;

namespace Application.Features.Explorar.Interfaces;

public interface IExplorarReadRepository
{
    /// <summary>
    /// Publicaciones activas más recientes. Con categoriaIds null no filtra por categoría.
    /// </summary>
    Task<IReadOnlyList<TarjetaPublicacionDto>> ListarActivasRecientesAsync(
        IReadOnlyCollection<short>? categoriaIds,
        int maximo,
        CancellationToken cancellationToken = default);
}
