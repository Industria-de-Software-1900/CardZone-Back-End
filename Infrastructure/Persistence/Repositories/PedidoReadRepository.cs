using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PedidoReadRepository : IPedidoReadRepository
{
    private readonly AppDbContext _dbContext;

    public PedidoReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> TienePedidoEnCursoAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var estadosEnCurso = EstadosPedido.EnCurso.ToList();

        return await _dbContext.Pedidos
            .AsNoTracking()
            .AnyAsync(p => p.PublicacionId == publicacionId && estadosEnCurso.Contains(p.Estado), cancellationToken);
    }
}
