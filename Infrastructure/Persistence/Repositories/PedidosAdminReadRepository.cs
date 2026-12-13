using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PedidosAdminReadRepository : IPedidosAdminReadRepository
{
    private readonly AppDbContext _dbContext;

    public PedidosAdminReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<PedidoAdminDto>> ListarAsync(
        FiltroPedidosAdmin filtro, CancellationToken cancellationToken = default)
    {
        var pedidos = _dbContext.Pedidos.AsNoTracking();

        if (filtro.Estado is not null)
            pedidos = pedidos.Where(p => p.Estado == filtro.Estado);
        if (filtro.UsuarioId.HasValue)
            pedidos = pedidos.Where(p => p.CompradorId == filtro.UsuarioId.Value || p.VendedorId == filtro.UsuarioId.Value);
        if (filtro.Desde.HasValue)
            pedidos = pedidos.Where(p => p.CreadoEn >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue)
            pedidos = pedidos.Where(p => p.CreadoEn < filtro.Hasta.Value);

        var (items, total) = await (
                from p in pedidos
                join pub in _dbContext.Publicaciones on p.PublicacionId equals pub.Id
                join c in _dbContext.Users on p.CompradorId equals c.Id
                join v in _dbContext.Users on p.VendedorId equals v.Id
                orderby p.CreadoEn descending, p.Id
                select new PedidoAdminDto(
                    p.Id, p.PublicacionId, pub.Titulo, p.CompradorId, c.NombreUsuario, p.VendedorId, v.NombreUsuario,
                    p.Total, p.MetodoPago, p.Estado, p.CreadoEn))
            .PaginarAsync(filtro, cancellationToken);

        return new PaginadoResponse<PedidoAdminDto>(items, filtro.Pagina, filtro.TamanoPagina, total);
    }
}
