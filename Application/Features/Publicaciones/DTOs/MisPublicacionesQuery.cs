namespace Application.Features.Publicaciones.DTOs;

/// <summary>
/// Filtros de GET /publicaciones/mias. Sin estado devuelve todas las no eliminadas.
/// </summary>
public record MisPublicacionesQuery
{
    public string? Estado { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}
