using Application.Features.Explorar.Interfaces;
using CardZone.Contracts.Publicaciones;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ExplorarReadRepository : IExplorarReadRepository
{
    private readonly AppDbContext _dbContext;

    public ExplorarReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TarjetaPublicacionDto>> ListarActivasRecientesAsync(
        IReadOnlyCollection<short>? categoriaIds,
        int maximo,
        CancellationToken cancellationToken = default)
    {
        var publicaciones = _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.EliminadoEn == null && p.Estado == EstadosPublicacion.Activa);

        if (categoriaIds is not null)
        {
            var ids = categoriaIds.ToList();
            publicaciones = publicaciones.Where(p => ids.Contains(p.CategoriaId));
        }

        return await publicaciones
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .Take(maximo)
            .Select(p => new TarjetaPublicacionDto(
                p.Id,
                p.Titulo,
                p.Precio,
                p.Modalidad,
                p.Fotos
                    .OrderBy(f => f.Orden)
                    .Select(f => f.Url)
                    .FirstOrDefault(),
                p.CondicionVerificada ?? p.CondicionDeclarada,
                p.Ciudad,
                p.CondicionVerificada != null))
            .ToListAsync(cancellationToken);
    }
}
