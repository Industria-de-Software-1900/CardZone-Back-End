using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Rules;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-10.1: pedido, su último pago y, si fue rechazado, la nota del rechazo (hasta 3 consultas).</summary>
public class PagoReadRepository : IPagoReadRepository
{
    private readonly AppDbContext _dbContext;

    public PagoReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DatosPagoPedido?> ObtenerAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var pedido = await _dbContext.Pedidos
            .AsNoTracking()
            .Where(p => p.Id == pedidoId)
            .Select(p => new { p.Id, p.CompradorId, p.VendedorId, p.Total })
            .SingleOrDefaultAsync(cancellationToken);

        if (pedido is null)
            return null;

        var pago = await _dbContext.Transacciones
            .AsNoTracking()
            .Where(t => t.PedidoId == pedidoId && t.Concepto == EstadosTransaccion.ConceptoPedido)
            .OrderByDescending(t => t.CreadaEn)
            .Select(t => new { t.Estado, t.ComprobanteUrl, t.CreadaEn })
            .FirstOrDefaultAsync(cancellationToken);

        string? notaRechazo = null;
        if (pago?.Estado == EstadosTransaccion.Rechazada)
        {
            notaRechazo = await _dbContext.HistorialEstadosPedido
                .AsNoTracking()
                .Where(h => h.PedidoId == pedidoId
                            && h.Nota != null
                            && h.Nota.StartsWith(NotaRechazoPago.Prefijo))
                .OrderByDescending(h => h.Fecha)
                .ThenByDescending(h => h.Id)
                .Select(h => h.Nota)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new DatosPagoPedido(
            pedido.Id,
            pedido.CompradorId,
            pedido.VendedorId,
            pedido.Total,
            pago?.Estado,
            pago?.ComprobanteUrl,
            pago?.CreadaEn,
            notaRechazo);
    }
}
