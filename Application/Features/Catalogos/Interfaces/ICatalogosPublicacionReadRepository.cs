using Application.Features.Catalogos.DTOs;

namespace Application.Features.Catalogos.Interfaces;

public interface ICatalogosPublicacionReadRepository
{
    Task<IReadOnlyList<CategoriaDto>> ObtenerCategoriasAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ItemCatalogoDto>> ObtenerJuegosActivosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ItemCatalogoDto>> ObtenerPlataformasActivasAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CondicionDto>> ObtenerGuiaCondicionesAsync(CancellationToken cancellationToken = default);
}
