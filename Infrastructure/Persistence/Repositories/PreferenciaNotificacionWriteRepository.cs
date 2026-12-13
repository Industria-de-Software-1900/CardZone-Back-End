using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PreferenciaNotificacionWriteRepository : IPreferenciaNotificacionWriteRepository
{
    private readonly AppDbContext _dbContext;

    public PreferenciaNotificacionWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PreferenciaNotificacion>> ObtenerDelUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.PreferenciasNotificacion
            .Where(p => p.UsuarioId == usuarioId)
            .ToListAsync(cancellationToken);

    public void Agregar(PreferenciaNotificacion preferencia) => _dbContext.PreferenciasNotificacion.Add(preferencia);
}
