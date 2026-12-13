using System.Globalization;

namespace Core.Rules;

/// <summary>HU-07.2: textos del mensaje de sistema que cada cambio de oferta publica en el chat.</summary>
public static class TextosOfertaChat
{
    public const string Rechazo = "Rechazó la oferta";
    public const string Vencio = "La oferta venció sin respuesta";

    public static string Ofrecio(decimal monto) => $"Ofreció {Lempiras(monto)}";
    public static string Contraoferto(decimal monto) => $"Contraofertó {Lempiras(monto)}";
    public static string Acepto(decimal monto) => $"Aceptó la oferta de {Lempiras(monto)}";

    private static string Lempiras(decimal monto) => "L " + monto.ToString("N2", CultureInfo.InvariantCulture);
}
