using Application.Features.Pagos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PagoWriteRepository : IPagoWriteRepository
{
    private readonly AppDbContext _dbContext;

    public PagoWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        _dbContext.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId, cancellationToken);

    public Task<Transaccion?> ObtenerUltimoPagoAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        _dbContext.Transacciones
            .Where(t => t.PedidoId == pedidoId && t.Concepto == EstadosTransaccion.ConceptoPedido)
            .OrderByDescending(t => t.CreadaEn)
            .FirstOrDefaultAsync(cancellationToken);

    public void AgregarTransaccion(Transaccion transaccion) => _dbContext.Transacciones.Add(transaccion);

    public void AgregarHistorial(HistorialEstadoPedido historial) => _dbContext.HistorialEstadosPedido.Add(historial);
}
