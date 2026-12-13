using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PreferenciaNotificacionReadRepository : IPreferenciaNotificacionReadRepository
{
    private readonly AppDbContext _dbContext;

    public PreferenciaNotificacionReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PreferenciaGuardada>> ListarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.PreferenciasNotificacion
            .AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId)
            .Select(p => new PreferenciaGuardada(p.Tipo, p.Canal, p.Activa))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> ListarCanalesDesactivadosAsync(
        Guid usuarioId,
        string tipo,
        CancellationToken cancellationToken = default) =>
        await _dbContext.PreferenciasNotificacion
            .AsNoTracking()
            .Where(p => p.UsuarioId == usuarioId && p.Tipo == tipo && !p.Activa)
            .Select(p => p.Canal)
            .ToListAsync(cancellationToken);
}
