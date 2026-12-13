using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class NotificacionWriteRepository : INotificacionWriteRepository
{
    private readonly AppDbContext _dbContext;

    public NotificacionWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(Notificacion notificacion) => _dbContext.Notificaciones.Add(notificacion);

    public Task<Notificacion?> ObtenerDelUsuarioAsync(Guid id, Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Notificaciones.FirstOrDefaultAsync(n => n.Id == id && n.UsuarioId == usuarioId, cancellationToken);

    public Task<int> MarcarTodasLeidasAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken cancellationToken = default)
    {
        var leidaEn = ahora.ToUniversalTime();
        return _dbContext.Notificaciones
            .Where(n => n.UsuarioId == usuarioId && n.LeidaEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.LeidaEn, leidaEn), cancellationToken);
    }
}
