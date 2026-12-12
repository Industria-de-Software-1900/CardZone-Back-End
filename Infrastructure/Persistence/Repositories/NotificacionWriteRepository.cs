using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;

namespace Infrastructure.Persistence.Repositories;

public class NotificacionWriteRepository : INotificacionWriteRepository
{
    private readonly AppDbContext _dbContext;

    public NotificacionWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(Notificacion notificacion) => _dbContext.Notificaciones.Add(notificacion);
}
