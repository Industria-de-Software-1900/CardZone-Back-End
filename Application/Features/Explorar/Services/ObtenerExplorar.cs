using Application.Features.Catalogos.Interfaces;
using Application.Features.Explorar.Interfaces;
using CardZone.Contracts.Explorar;
using Core.Enums;

namespace Application.Features.Explorar.Services;

public class ObtenerExplorar : IObtenerExplorar
{
    public const int PublicacionesPorSeccion = 10;

    private readonly IObtenerCatalogosPublicacion _catalogos;
    private readonly IExplorarReadRepository _readRepository;

    public ObtenerExplorar(IObtenerCatalogosPublicacion catalogos, IExplorarReadRepository readRepository)
    {
        _catalogos = catalogos;
        _readRepository = readRepository;
    }

    public async Task<ExplorarResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        // El catálogo está cacheado: resolver aquí los ids permite filtrar por categoria_id y usar
        // ix_publicacion_estado_categoria sin join a categoria.
        var catalogos = await _catalogos.EjecutarAsync(cancellationToken);
        short[] IdsDeTipo(TipoCategoria tipo) =>
            catalogos.Categorias.Where(c => c.Tipo == tipo.ToString()).Select(c => c.Id).ToArray();

        // Secuencial: las tres consultas comparten el DbContext (no admite operaciones en paralelo).
        var cartas = await SeccionAsync("cartas", "Cartas", IdsDeTipo(TipoCategoria.Carta), cancellationToken);
        var videojuegos = await SeccionAsync("videojuegos", "Videojuegos", IdsDeTipo(TipoCategoria.Videojuego), cancellationToken);
        var recientes = await SeccionAsync("recientes", "Recientes", null, cancellationToken);

        return new ExplorarResponse([cartas, videojuegos, recientes]);
    }

    private async Task<SeccionExplorarDto> SeccionAsync(
        string clave, string titulo, short[]? categoriaIds, CancellationToken cancellationToken)
    {
        var publicaciones = await _readRepository.ListarActivasRecientesAsync(
            categoriaIds, PublicacionesPorSeccion, cancellationToken);

        return new SeccionExplorarDto(clave, titulo, publicaciones);
    }
}
