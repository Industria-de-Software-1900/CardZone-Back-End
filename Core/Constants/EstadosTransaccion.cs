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
    public const string ConceptoDestacado = "Destacado";
    public const string ConceptoSuscripcion = "Suscripcion";
    public const string ConceptoReembolso = "Reembolso";

    public static readonly IReadOnlyList<string> Todos = [Pendiente, ComprobanteEnviado, Confirmada, Rechazada, Reembolsada];

    public static readonly IReadOnlyList<string> Conceptos =
        [ConceptoPedido, ConceptoDestacado, ConceptoSuscripcion, ConceptoReembolso];
}
