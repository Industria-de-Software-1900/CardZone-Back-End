namespace Application.Features.Pedidos.DTOs;

/// <summary>Valores de ?rol= en GET /api/v1/pedidos.</summary>
public static class RolPedido
{
    public const string Comprador = "comprador";
    public const string Vendedor = "vendedor";

    public static readonly IReadOnlyList<string> Todos = [Comprador, Vendedor];

    public static bool EsVendedor(string? rol) => string.Equals(rol, Vendedor, StringComparison.OrdinalIgnoreCase);
}
