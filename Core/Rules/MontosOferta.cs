using System.Globalization;

namespace Core.Rules;

/// <summary>
/// HU-07.2 (R3, R4, R7): topes de una oferta o contraoferta. Devuelven el mensaje de error (para errors.monto)
/// o null si el monto es válido.
/// </summary>
public static class MontosOferta
{
    public const decimal PorcentajeMinimo = 0.5m;

    private static readonly CultureInfo Formato = CultureInfo.InvariantCulture;

    /// <summary>50 % del precio, redondeado al centavo hacia arriba.</summary>
    public static decimal Minimo(decimal precioPublicado) =>
        Math.Ceiling(precioPublicado * PorcentajeMinimo * 100m) / 100m;

    public static string Lempiras(decimal monto) => "L " + monto.ToString("N2", Formato);

    /// <summary>R3 y R4: 0 &lt; monto &lt; precio y monto ≥ 50 % del precio.</summary>
    public static string? ValidarOferta(decimal monto, decimal precioPublicado)
    {
        if (monto >= precioPublicado)
            return $"La oferta debe ser menor que el precio publicado ({Lempiras(precioPublicado)}).";

        var minimo = Minimo(precioPublicado);
        return monto < minimo ? $"La oferta mínima es {Lempiras(minimo)}." : null;
    }

    /// <summary>R7: estrictamente entre el último monto del comprador y el último del vendedor; además R3 y R4.</summary>
    public static string? ValidarContraoferta(
        decimal monto, decimal precioPublicado, decimal ultimoComprador, decimal ultimoVendedor)
    {
        var bajo = Math.Min(ultimoComprador, ultimoVendedor);
        var alto = Math.Max(ultimoComprador, ultimoVendedor);
        if (monto <= bajo || monto >= alto)
            return $"La contraoferta debe estar entre {Lempiras(bajo)} y {Lempiras(alto)}.";

        return ValidarOferta(monto, precioPublicado);
    }
}
