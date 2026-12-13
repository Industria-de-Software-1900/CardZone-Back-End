using Application.Common.DTOs;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-05.3: historial de compras y ventas con foto de portada, título y la otra parte.</summary>
public class HistorialPedidosReadRepository : IHistorialPedidosReadRepository
{
    private readonly AppDbContext _dbContext;

    public HistorialPedidosReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<PedidoResumenDto>> ListarAsync(
        Guid usuarioId, bool comoVendedor, string? estado, int pagina, int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var pedidos = _dbContext.Pedidos.AsNoTracking()
            .Where(p => comoVendedor ? p.VendedorId == usuarioId : p.CompradorId == usuarioId);

        if (estado is not null)
            pedidos = pedidos.Where(p => p.Estado == estado);

        var total = await pedidos.CountAsync(cancellationToken);

        var items = await (
                from p in pedidos
                join pub in _dbContext.Publicaciones on p.PublicacionId equals pub.Id
                join otro in _dbContext.Users on (comoVendedor ? p.CompradorId : p.VendedorId) equals otro.Id
                orderby p.CreadoEn descending, p.Id
                select new PedidoResumenDto(
                    p.Id,
                    p.PublicacionId,
                    pub.Titulo,
                    pub.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                    p.Total,
                    p.Estado,
                    p.MetodoPago,
                    p.CreadoEn,
                    new ContrapartePedidoDto(otro.Id, otro.NombreUsuario, otro.FotoUrl)))
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<PedidoResumenDto>(items, pagina, tamanoPagina, total);
    }
}
