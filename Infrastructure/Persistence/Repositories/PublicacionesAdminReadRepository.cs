using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PublicacionesAdminReadRepository : IPublicacionesAdminReadRepository
{
    private readonly AppDbContext _dbContext;

    public PublicacionesAdminReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<PublicacionAdminDto>> ListarAsync(
        FiltroPublicacionesAdmin filtro, CancellationToken cancellationToken = default)
    {
        var publicaciones = _dbContext.Publicaciones.AsNoTracking();

        if (!filtro.IncluirEliminadas)
            publicaciones = publicaciones.Where(p => p.EliminadoEn == null);
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim().ToLower();
            publicaciones = publicaciones.Where(p => p.Titulo.ToLower().Contains(texto));
        }
        if (filtro.Estado is not null)
            publicaciones = publicaciones.Where(p => p.Estado == filtro.Estado);
        if (filtro.VendedorId.HasValue)
            publicaciones = publicaciones.Where(p => p.VendedorId == filtro.VendedorId.Value);
        if (filtro.Desde.HasValue)
            publicaciones = publicaciones.Where(p => p.CreadoEn >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue)
            publicaciones = publicaciones.Where(p => p.CreadoEn < filtro.Hasta.Value);

        var (items, total) = await publicaciones
            .Join(_dbContext.Users, p => p.VendedorId, u => u.Id, (p, u) => new { p, Vendedor = u.NombreUsuario })
            .OrderByDescending(x => x.p.CreadoEn)
            .ThenBy(x => x.p.Id)
            .Select(x => new PublicacionAdminDto(
                x.p.Id, x.p.Titulo, x.p.VendedorId, x.Vendedor, x.p.Estado, x.p.Modalidad, x.p.Precio,
                x.p.Ciudad, x.p.CreadoEn, x.p.EliminadoEn))
            .PaginarAsync(filtro, cancellationToken);

        return new PaginadoResponse<PublicacionAdminDto>(items, filtro.Pagina, filtro.TamanoPagina, total);
    }
}
