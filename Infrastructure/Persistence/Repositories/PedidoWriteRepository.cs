using Application.Features.Pedidos.Interfaces;
using CardZone.Infrastructure.Persistence;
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

    public void Agregar(Pedido pedido) => _dbContext.Pedidos.Add(pedido);

    public void AgregarHistorial(HistorialEstadoPedido historial) => _dbContext.HistorialEstadosPedido.Add(historial);
}
