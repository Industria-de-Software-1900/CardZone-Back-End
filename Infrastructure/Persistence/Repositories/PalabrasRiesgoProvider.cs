using Application.Features.Mensajes.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Rules;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>Lee las palabras activas de palabra_riesgo y las normaliza para DetectorRiesgo.</summary>
public class PalabrasRiesgoProvider : IPalabrasRiesgoProvider
{
    private readonly AppDbContext _dbContext;

    public PalabrasRiesgoProvider(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<string>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        var palabras = await _dbContext.PalabrasRiesgo
            .AsNoTracking()
            .Where(p => p.Activa)
            .Select(p => p.Palabra)
            .ToListAsync(cancellationToken);

        return palabras
            .Select(DetectorRiesgo.Normalizar)
            .Where(p => p.Length > 0)
            .Distinct()
            .ToList();
    }
}
