using Application.Common.DTOs;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-14.1: bandeja del usuario (usa ix_notificacion_usuario) y datos de contacto para los canales.</summary>
public class NotificacionReadRepository : INotificacionReadRepository
{
    private readonly AppDbContext _dbContext;

    public NotificacionReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<NotificacionDto>> ListarAsync(
        Guid usuarioId,
        ListarNotificacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        var notificaciones = _dbContext.Notificaciones
            .AsNoTracking()
            .Where(n => n.UsuarioId == usuarioId);

        if (query.SoloNoLeidas)
            notificaciones = notificaciones.Where(n => n.LeidaEn == null);

        var total = await notificaciones.CountAsync(cancellationToken);

        var items = await notificaciones
            .OrderByDescending(n => n.CreadaEn)
            .ThenBy(n => n.Id)
            .Skip((query.Pagina - 1) * query.TamanoPagina)
            .Take(query.TamanoPagina)
            .Select(n => new NotificacionDto(n.Id, n.Tipo, n.Titulo, n.Texto, n.Enlace, n.CreadaEn, n.LeidaEn))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<NotificacionDto>(items, query.Pagina, query.TamanoPagina, total);
    }

    public Task<int> ContarNoLeidasAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Notificaciones
            .AsNoTracking()
            .CountAsync(n => n.UsuarioId == usuarioId && n.LeidaEn == null, cancellationToken);

    public Task<DestinatarioNotificacion?> ObtenerDestinatarioAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new DestinatarioNotificacion(u.NombreUsuario, u.Email))
            .FirstOrDefaultAsync(cancellationToken);
}
