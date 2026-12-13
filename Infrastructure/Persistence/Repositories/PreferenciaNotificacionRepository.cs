using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PreferenciaNotificacionRepository : IPreferenciaNotificacionRepository
{
    private readonly AppDbContext _dbContext;

    public PreferenciaNotificacionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> EstaActivoAsync(
        Guid usuarioId, string tipo, string canal, CancellationToken cancellationToken = default)
    {
        // Sin fila = activo; solo una preferencia con Activa = false lo apaga.
        var apagado = await _dbContext.PreferenciasNotificacion
            .AnyAsync(p => p.UsuarioId == usuarioId && p.Tipo == tipo && p.Canal == canal && !p.Activa, cancellationToken);

        return !apagado;
    }
}
