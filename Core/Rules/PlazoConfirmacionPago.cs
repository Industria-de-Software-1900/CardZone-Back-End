namespace Core.Rules;

/// <summary>
/// HU-10.1: el vendedor tiene 48 horas desde que se sube el comprobante para confirmarlo o rechazarlo.
/// Vencido el plazo, el pago se alerta a moderación.
/// </summary>
public static class PlazoConfirmacionPago
{
    public static readonly TimeSpan Plazo = TimeSpan.FromHours(48);

    public static DateTimeOffset VenceEn(DateTimeOffset comprobanteSubidoEn) => comprobanteSubidoEn + Plazo;

    /// <summary>Comprobantes subidos en o antes de este instante ya vencieron.</summary>
    public static DateTimeOffset LimiteVencidos(DateTimeOffset ahora) => ahora - Plazo;

    public static bool EstaVencido(DateTimeOffset comprobanteSubidoEn, DateTimeOffset ahora) =>
        comprobanteSubidoEn <= LimiteVencidos(ahora);
}
