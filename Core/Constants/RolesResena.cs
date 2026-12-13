namespace Core.Constants;

/// <summary>Papel que tuvo en el pedido la persona calificada (valores del CHECK de resena.rol).</summary>
public static class RolesResena
{
    public const string Vendedor = "Vendedor";
    public const string Comprador = "Comprador";

    public static readonly IReadOnlyList<string> Todos = [Vendedor, Comprador];
}
