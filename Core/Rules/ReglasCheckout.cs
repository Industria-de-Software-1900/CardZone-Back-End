using Core.Constants;

namespace Core.Rules;

/// <summary>
/// HU-05.1: combinaciones de pago y entrega, y costo de entrega. El efectivo se paga al verse en persona
/// y el pago contra entrega solo existe con encomienda (igual que el front).
/// </summary>
public static class ReglasCheckout
{
    public const int LongitudMinimaPuntoEncuentro = 3;
    public const int LongitudMaximaPuntoEncuentro = 200;

    public static bool EntregaCompatible(string metodoPago, string tipoEntrega) => metodoPago switch
    {
        MetodosPagoPublicacion.Efectivo => tipoEntrega == TiposEntregaPublicacion.EnPersona,
        MetodosPagoPublicacion.ContraEntrega => tipoEntrega == TiposEntregaPublicacion.Encomienda,
        _ => TiposEntregaPublicacion.Todos.Contains(tipoEntrega)
    };

    /// <summary>El envío solo se cobra con encomienda.</summary>
    public static decimal CostoEntrega(string tipoEntrega, decimal costoEnvio) =>
        tipoEntrega == TiposEntregaPublicacion.Encomienda ? costoEnvio : 0m;
}
