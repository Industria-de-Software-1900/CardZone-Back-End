using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using Core.Constants;

namespace Application.Features.Catalogos.Services;

public class ObtenerCatalogosPublicacion : IObtenerCatalogosPublicacion
{
    private readonly ICatalogosPublicacionReadRepository _readRepository;

    public ObtenerCatalogosPublicacion(ICatalogosPublicacionReadRepository readRepository)
    {
        _readRepository = readRepository;
    }

    public async Task<CatalogosPublicacionResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var categorias = await _readRepository.ObtenerCategoriasAsync(cancellationToken);
        var juegos = await _readRepository.ObtenerJuegosActivosAsync(cancellationToken);
        var plataformas = await _readRepository.ObtenerPlataformasActivasAsync(cancellationToken);
        var condiciones = await _readRepository.ObtenerGuiaCondicionesAsync(cancellationToken);

        var guiaPorTipo = condiciones
            .GroupBy(c => c.Tipo)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CondicionDto>)g.OrderBy(c => c.Orden).ToList());

        return new CatalogosPublicacionResponse(
            categorias,
            juegos,
            plataformas,
            IdiomasCarta.Todos,
            RegionesVideojuego.Todas,
            guiaPorTipo);
    }
}
