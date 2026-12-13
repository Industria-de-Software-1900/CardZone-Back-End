using Application.Features.Pedidos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-05.1: creación de pedidos con la publicación bloqueada (FOR UPDATE) durante la transacción.</summary>
public class PedidoWriteRepository : IPedidoWriteRepository
{
    private readonly AppDbContext _dbContext;

    public PedidoWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Publicacion?> BloquearPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Publicaciones
            .FromSql($"SELECT * FROM publicacion WHERE id = {publicacionId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Pedido?> ObtenerPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default) =>
        _dbContext.Pedidos.FirstOrDefaultAsync(p => p.Id == pedidoId, cancellationToken);

    public Task<Publicacion?> ObtenerPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Publicaciones.FirstOrDefaultAsync(p => p.Id == publicacionId, cancellationToken);

    public async Task<IReadOnlyList<Pedido>> ListarEnEntregaDesdeAntesDeAsync(
        DateTimeOffset limite, int maximo, CancellationToken cancellationToken = default) =>
        await (
                from p in _dbContext.Pedidos
                where p.Estado == EstadosPedido.Enviado || p.Estado == EstadosPedido.EnPuntoEntrega
                let entregadoEn = _dbContext.HistorialEstadosPedido
                    .Where(h => h.PedidoId == p.Id && h.EstadoNuevo == p.Estado)
                    .Max(h => (DateTimeOffset?)h.Fecha)
                where entregadoEn != null && entregadoEn <= limite
                orderby entregadoEn
                select p)
            .Take(maximo)
            .ToListAsync(cancellationToken);

    public void Agregar(Pedido pedido) => _dbContext.Pedidos.Add(pedido);

    public void AgregarHistorial(HistorialEstadoPedido historial) => _dbContext.HistorialEstadosPedido.Add(historial);
}
