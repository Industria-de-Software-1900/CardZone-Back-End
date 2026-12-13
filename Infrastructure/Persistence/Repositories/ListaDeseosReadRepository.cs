using Application.Common.DTOs;
using Application.Features.Deseos.DTOs;
using Application.Features.Deseos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ListaDeseosReadRepository : IListaDeseosReadRepository
{
    private readonly AppDbContext _dbContext;

    public ListaDeseosReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<DeseoDto>> ListarAsync(
        Guid usuarioId,
        ListarDeseosQuery query,
        CancellationToken cancellationToken = default)
    {
        var deseos =
            from d in _dbContext.Deseos.AsNoTracking()
            join p in _dbContext.Publicaciones.AsNoTracking() on d.PublicacionId equals p.Id
            where d.UsuarioId == usuarioId && p.EliminadoEn == null
            select new { d, p };

        var total = await deseos.CountAsync(cancellationToken);

        var items = await deseos
            .OrderByDescending(x => x.d.CreadoEn)
            .ThenBy(x => x.d.PublicacionId)
            .Skip((query.Pagina - 1) * query.TamanoPagina)
            .Take(query.TamanoPagina)
            .Select(x => new DeseoDto(
                x.p.Id,
                x.p.Titulo,
                x.p.Precio,
                x.p.Modalidad,
                x.p.Estado,
                x.p.Estado == EstadosPublicacion.Activa,
                x.p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                x.d.CreadoEn))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<DeseoDto>(items, query.Pagina, query.TamanoPagina, total);
    }
}
