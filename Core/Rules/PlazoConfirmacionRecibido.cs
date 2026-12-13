namespace Core.Rules;

/// <summary>HU-05.2: si el comprador no confirma, el pedido se completa solo a los 7 días del envío.</summary>
public static class PlazoConfirmacionRecibido
{
    public const int Dias = 7;

    /// <summary>Los pedidos enviados antes de este momento ya se pueden completar solos.</summary>
    public static DateTimeOffset EnviadosAntesDe(DateTimeOffset ahora) => ahora.AddDays(-Dias);
}
