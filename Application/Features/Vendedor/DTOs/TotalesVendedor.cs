namespace Application.Features.Vendedor.DTOs;

/// <summary>Agregados que el repositorio calcula para el resumen del vendedor (HU-10.2).</summary>
public record TotalesVendedor(
    int VentasCantidad,
    decimal VentasMonto,
    int PorCobrarCantidad,
    decimal PorCobrarMonto,
    int ComprobantesPorConfirmar,
    int PedidosPorEnviar,
    int OfertasSinResponder);
