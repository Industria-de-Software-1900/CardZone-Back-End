using Application.Features.Verificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class SolicitudVerificacionRepository : ISolicitudVerificacionRepository
{
    private readonly AppDbContext _dbContext;

    public SolicitudVerificacionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExisteAbiertaAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.SolicitudesVerificacion.AnyAsync(
            s => s.PublicacionId == publicacionId &&
                 (s.Estado == EstadoSolicitudVerificacion.Pendiente || s.Estado == EstadoSolicitudVerificacion.EnRevision),
            cancellationToken);

    public Task<SolicitudVerificacion?> ObtenerAsync(Guid solicitudId, CancellationToken cancellationToken = default) =>
        _dbContext.SolicitudesVerificacion.FirstOrDefaultAsync(s => s.Id == solicitudId, cancellationToken);

    public void Agregar(SolicitudVerificacion solicitud) => _dbContext.SolicitudesVerificacion.Add(solicitud);
}
