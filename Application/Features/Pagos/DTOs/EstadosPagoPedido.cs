namespace Application.Features.Pagos.DTOs;

/// <summary>
/// Estado del pago que ve el cliente. Se deriva del último pago del pedido (transaccion.estado);
/// sin pago registrado, el comprador aún debe subir el comprobante.
/// </summary>
public static class EstadosPagoPedido
{
    public const string PendienteComprobante = "PendienteComprobante";
    public const string ComprobanteEnviado = "ComprobanteEnviado";
    public const string Confirmado = "Confirmado";
    public const string Rechazado = "Rechazado";
    public const string Reembolsado = "Reembolsado";
}

/// <summary>Quién consulta el pedido: decide qué acciones muestra el cliente.</summary>
public static class RolesPedido
{
    public const string Comprador = "comprador";
    public const string Vendedor = "vendedor";
}
