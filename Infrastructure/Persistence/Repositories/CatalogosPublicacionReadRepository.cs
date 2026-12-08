using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class CatalogosPublicacionReadRepository : ICatalogosPublicacionReadRepository
{
    private readonly AppDbContext _dbContext;

    public CatalogosPublicacionReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CategoriaDto>> ObtenerCategoriasAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categorias
            .AsNoTracking()
            .OrderBy(c => c.Orden)
            .ThenBy(c => c.Id)
            .Select(c => new CategoriaDto(c.Id, c.Codigo, c.Nombre, c.Tipo.ToString(), c.Orden))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ItemCatalogoDto>> ObtenerJuegosActivosAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Juegos
            .AsNoTracking()
            .Where(j => j.Activo)
            .OrderBy(j => j.Nombre)
            .Select(j => new ItemCatalogoDto(j.Id, j.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ItemCatalogoDto>> ObtenerPlataformasActivasAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Plataformas
            .AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new ItemCatalogoDto(p.Id, p.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CondicionDto>> ObtenerGuiaCondicionesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.GuiaCondiciones
            .AsNoTracking()
            .OrderBy(g => g.Tipo)
            .ThenBy(g => g.Orden)
            .Select(g => new CondicionDto(g.Tipo.ToString(), g.Codigo, g.Nombre, g.Descripcion, g.FotoUrl, g.Orden))
            .ToListAsync(cancellationToken);
    }
}
