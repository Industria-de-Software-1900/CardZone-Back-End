using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ConfiguracionPrecioRepository : IConfiguracionPrecioRepository
{
    private readonly AppDbContext _dbContext;

    public ConfiguracionPrecioRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PrecioVigente?> ObtenerVigenteAsync(
        string clave, DateTimeOffset ahora, CancellationToken cancellationToken = default)
    {
        // Misma regla que la vista precio_vigente, pero con "ahora" explícito y la fecha del próximo cambio.
        var precios = _dbContext.ConfiguracionesPrecio.AsNoTracking().Where(p => p.Clave == clave);

        return await precios
            .Where(p => p.VigenteDesde <= ahora)
            .OrderByDescending(p => p.VigenteDesde)
            .Select(p => new PrecioVigente(
                p.Clave,
                p.Monto,
                p.Moneda,
                p.VigenteDesde,
                precios.Where(f => f.VigenteDesde > ahora).Min(f => (DateTimeOffset?)f.VigenteDesde)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RegistroPrecio>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ConfiguracionesPrecio
            .AsNoTracking()
            .OrderBy(p => p.Clave)
            .ThenByDescending(p => p.VigenteDesde)
            .Select(p => new RegistroPrecio(p.Clave, p.Monto, p.Moneda, p.VigenteDesde, p.CreadoPor))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExisteClaveAsync(string clave, CancellationToken cancellationToken = default) =>
        _dbContext.ConfiguracionesPrecio.AnyAsync(p => p.Clave == clave, cancellationToken);

    public Task<bool> ExisteVigenciaAsync(
        string clave, DateTimeOffset vigenteDesde, CancellationToken cancellationToken = default) =>
        _dbContext.ConfiguracionesPrecio.AnyAsync(p => p.Clave == clave && p.VigenteDesde == vigenteDesde, cancellationToken);

    public void Agregar(ConfiguracionPrecio precio) => _dbContext.ConfiguracionesPrecio.Add(precio);
}
