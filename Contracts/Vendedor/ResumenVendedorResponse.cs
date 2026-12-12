namespace CardZone.Contracts.Vendedor;

/// <summary>HU-10.2: totales del mes (hora de Honduras) y acciones pendientes del vendedor.</summary>
public record ResumenVendedorResponse(
    VentasMesDto VentasMes,
    PorCobrarDto PorCobrar,
    IReadOnlyList<AccionPendienteDto> Acciones);

/// <summary>Mes en formato "yyyy-MM"; Monto en HNL.</summary>
public record VentasMesDto(string Mes, int Cantidad, decimal Monto, string Moneda);

/// <summary>Pedidos cuyo dinero aún no se recibe; Monto en HNL.</summary>
public record PorCobrarDto(int Cantidad, decimal Monto, string Moneda);

/// <summary>Tipo: uno de <see cref="TiposAccionPendiente"/>.</summary>
public record AccionPendienteDto(string Tipo, int Cantidad);

public static class TiposAccionPendiente
{
    public const string ComprobantesPorConfirmar = "ComprobantesPorConfirmar";
    public const string PedidosPorEnviar = "PedidosPorEnviar";
    public const string OfertasSinResponder = "OfertasSinResponder";
}
