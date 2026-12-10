namespace Application.Features.Busqueda.DTOs;

/// <summary>
/// Filtros de GET /publicaciones/buscar. Los filtros presentes se combinan con AND.
/// </summary>
public record BuscarPublicacionesQuery
{
    public string? Q { get; init; }
    public short? Categoria { get; init; }
    public short? Juego { get; init; }
    public short? Plataforma { get; init; }
    public string? Condicion { get; init; }
    public decimal? PrecioMin { get; init; }
    public decimal? PrecioMax { get; init; }
    public string? Ciudad { get; init; }
    public bool SoloVerificados { get; init; }
    public string Orden { get; init; } = OrdenBusqueda.Relevancia;
    public int Pagina { get; init; } = 1;
    public int Tamano { get; init; } = 20;
}
