using Application.Features.Vendedor.DTOs;
using Application.Features.Vendedor.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Rules;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>
/// HU-10.2: agregados del panel del vendedor sobre pedido, transaccion y oferta (3 consultas).
/// </summary>
public class ResumenVendedorReadRepository : IResumenVendedorReadRepository
{
    // Venta firme: el dinero ya se recibió o el pedido avanza sin pago previo.
    private static readonly string[] EstadosVenta =
    [
        EstadosPedido.Pagado, EstadosPedido.Enviado, EstadosPedido.EnPuntoEntrega,
        EstadosPedido.Recibido, EstadosPedido.Completado
    ];

    // Contra entrega: el dinero llega al entregar.
    private static readonly string[] EstadosContraEntregaPorCobrar =
        [EstadosPedido.Enviado, EstadosPedido.EnPuntoEntrega];

    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public ResumenVendedorReadRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<TotalesVendedor> ObtenerTotalesAsync(
        Guid vendedorId,
        DateTimeOffset inicioMesUtc,
        DateTimeOffset finMesUtc,
        CancellationToken cancellationToken = default)
    {
        var inicio = inicioMesUtc.ToUniversalTime();
        var fin = finMesUtc.ToUniversalTime();
        const string contraEntrega = MetodosPagoPublicacion.ContraEntrega;

        var pedidos = await _dbContext.Pedidos
            .AsNoTracking()
            .Where(p => p.VendedorId == vendedorId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                VentasCantidad = g.Count(p => EstadosVenta.Contains(p.Estado) && p.CreadoEn >= inicio && p.CreadoEn < fin),
                VentasMonto = g.Sum(p => EstadosVenta.Contains(p.Estado) && p.CreadoEn >= inicio && p.CreadoEn < fin
                    ? p.Total : 0m),
                PorCobrarCantidad = g.Count(p => p.Estado == EstadosPedido.Pendiente
                    || (p.MetodoPago == contraEntrega && EstadosContraEntregaPorCobrar.Contains(p.Estado))),
                PorCobrarMonto = g.Sum(p => p.Estado == EstadosPedido.Pendiente
                    || (p.MetodoPago == contraEntrega && EstadosContraEntregaPorCobrar.Contains(p.Estado))
                    ? p.Total : 0m),
                PorEnviar = g.Count(p => p.Estado == EstadosPedido.Pagado
                    || (p.Estado == EstadosPedido.Pendiente && p.MetodoPago == contraEntrega))
            })
            .SingleOrDefaultAsync(cancellationToken);

        var comprobantes = await _dbContext.Transacciones
            .AsNoTracking()
            .Where(t => t.Concepto == EstadosTransaccion.ConceptoPedido
                        && t.Estado == EstadosTransaccion.ComprobanteEnviado
                        && _dbContext.Pedidos.Any(p => p.Id == t.PedidoId && p.VendedorId == vendedorId))
            .CountAsync(cancellationToken);

        // HU-07.2: una oferta pendiente sin respuesta en 48 h ya está vencida aunque la fila siga en Pendiente.
        var limiteVigencia = _timeProvider.GetUtcNow().Subtract(NegociacionOferta.PlazoRespuesta).ToUniversalTime();
        var ofertas = await _dbContext.Ofertas
            .AsNoTracking()
            .Where(o => o.Estado == EstadosOferta.Pendiente
                        && o.AutorId != vendedorId
                        && o.CreadaEn > limiteVigencia
                        && _dbContext.Conversaciones.Any(c => c.Id == o.ConversacionId && c.VendedorId == vendedorId))
            .CountAsync(cancellationToken);

        return new TotalesVendedor(
            pedidos?.VentasCantidad ?? 0,
            pedidos?.VentasMonto ?? 0m,
            pedidos?.PorCobrarCantidad ?? 0,
            pedidos?.PorCobrarMonto ?? 0m,
            comprobantes,
            pedidos?.PorEnviar ?? 0,
            ofertas);
    }
}
