namespace Infrastructure.Pedidos;

/// <summary>Cierre automático de pedidos sin confirmación del comprador (HU-05.2).</summary>
public class CompletarPedidosOptions
{
    public const string SectionName = "CompletarPedidos";

    public bool Habilitado { get; set; } = true;

    /// <summary>Cada cuánto se buscan pedidos enviados hace 7 días o más.</summary>
    public int IntervaloMinutos { get; set; } = 60;
}
