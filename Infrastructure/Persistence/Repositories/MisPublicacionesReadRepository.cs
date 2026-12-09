using Application.Common.DTOs;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class MisPublicacionesReadRepository : IMisPublicacionesReadRepository
{
    private readonly AppDbContext _dbContext;

    public MisPublicacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<MiPublicacionResumenDto>> ListarAsync(
        Guid vendedorId,
        MisPublicacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        var publicaciones = _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.VendedorId == vendedorId && p.EliminadoEn == null);

        if (query.Estado is not null)
            publicaciones = publicaciones.Where(p => p.Estado == query.Estado);

        var total = await publicaciones.CountAsync(cancellationToken);

        var items = await publicaciones
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .Skip((query.Pagina - 1) * query.TamanoPagina)
            .Take(query.TamanoPagina)
            .Select(p => new MiPublicacionResumenDto(
                p.Id,
                p.Titulo,
                p.Precio,
                p.Modalidad,
                p.Estado,
                p.CondicionDeclarada,
                p.Fotos
                    .OrderBy(f => f.Orden)
                    .Select(f => f.Url)
                    .FirstOrDefault(),
                p.Vistas,
                p.CreadoEn,
                p.ActualizadoEn))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<MiPublicacionResumenDto>(items, query.Pagina, query.TamanoPagina, total);
    }
}
