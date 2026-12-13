namespace Application.Features.Pedidos.DTOs;

/// <summary>GET /api/v1/pedidos?rol=comprador|vendedor&amp;estado=&amp;pagina=&amp;tamanoPagina=</summary>
public class ListarPedidosQuery
{
    public string? Rol { get; init; }
    public string? Estado { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}
