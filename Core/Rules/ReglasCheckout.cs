using Core.Constants;
using Core.Exceptions;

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

    /// <summary>
    /// HU-07.2: pago y entrega del pedido de una oferta aceptada (el contrato no los pide). Prefiere el orden
    /// de MetodosPagoPublicacion.Todos y la encomienda, siempre dentro de lo que acepta el vendedor.
    /// </summary>
    /// <exception cref="ReglaNegocioException">El anuncio no tiene ninguna combinación válida.</exception>
    public static (string MetodoPago, string TipoEntrega) OpcionPorDefecto(
        IReadOnlyCollection<string> metodosPago, IReadOnlyCollection<string> tiposEntrega)
    {
        string[] entregasPreferidas = [TiposEntregaPublicacion.Encomienda, TiposEntregaPublicacion.EnPersona];

        foreach (var metodo in MetodosPagoPublicacion.Todos.Where(metodosPago.Contains))
        foreach (var entrega in entregasPreferidas.Where(tiposEntrega.Contains))
        {
            if (EntregaCompatible(metodo, entrega))
                return (metodo, entrega);
        }

        throw new ReglaNegocioException(
            CodigoSinOpcionDeEntrega, "El anuncio no tiene una combinación válida de pago y entrega.");
    }

    public const string CodigoSinOpcionDeEntrega = "SIN_OPCION_DE_ENTREGA";
}
