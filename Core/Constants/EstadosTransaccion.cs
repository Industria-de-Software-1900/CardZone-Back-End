namespace Core.Constants;

/// <summary>Valores de los CHECK de transaccion.estado y transaccion.concepto usados por la app.</summary>
public static class EstadosTransaccion
{
    public const string Pendiente = "Pendiente";
    public const string ComprobanteEnviado = "ComprobanteEnviado";
    public const string Confirmada = "Confirmada";
    public const string Rechazada = "Rechazada";
    public const string Reembolsada = "Reembolsada";

    public const string ConceptoPedido = "Pedido";
}
