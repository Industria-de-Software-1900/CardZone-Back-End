namespace Application.Features.Resenas.DTOs;

/// <summary>
/// Filtros de GET /usuarios/{id}/resenas. Rol = papel que tuvo el usuario en los pedidos calificados
/// ("Vendedor" o "Comprador"); sin rol devuelve todas.
/// </summary>
public record ResenasQuery
{
    public string? Rol { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}
