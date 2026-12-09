namespace Core.Constants;

/// <summary>Valores del CHECK ck_publicacion_metodos_pago.</summary>
public static class MetodosPagoPublicacion
{
    public const string Transferencia = "Transferencia";
    public const string Efectivo = "Efectivo";
    public const string ContraEntrega = "ContraEntrega";

    public static readonly IReadOnlyList<string> Todos = [Transferencia, Efectivo, ContraEntrega];
}
