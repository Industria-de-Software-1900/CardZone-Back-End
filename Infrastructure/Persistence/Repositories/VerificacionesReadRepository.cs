using Application.Common.DTOs;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class VerificacionesReadRepository : IVerificacionesReadRepository
{
    private readonly AppDbContext _dbContext;

    public VerificacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<VerificacionPendienteDto>> ListarPendientesAsync(
        Guid verificadorId,
        ListarVerificacionesPendientesQuery query,
        CancellationToken cancellationToken = default)
    {
        var pendientes =
            from s in _dbContext.SolicitudesVerificacion.AsNoTracking()
            join p in _dbContext.Publicaciones.AsNoTracking() on s.PublicacionId equals p.Id
            join u in _dbContext.Users.AsNoTracking() on p.VendedorId equals u.Id
            where p.EliminadoEn == null &&
                  (s.Estado == EstadoSolicitudVerificacion.Pendiente ||
                   (s.Estado == EstadoSolicitudVerificacion.EnRevision && s.AsignadoA == verificadorId))
            select new { s, p, u };

        var total = await pendientes.CountAsync(cancellationToken);

        var items = await pendientes
            .OrderBy(x => x.s.CreadoEn)
            .ThenBy(x => x.s.Id)
            .Skip((query.Pagina - 1) * query.Tamano)
            .Take(query.Tamano)
            .Select(x => new VerificacionPendienteDto(
                x.s.Id,
                x.p.Id,
                x.p.Titulo,
                x.p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                x.p.TipoCondicion,
                x.p.CondicionDeclarada,
                x.s.Estado.ToString(),
                x.s.CreadoEn,
                new VendedorVerificacionDto(x.u.Id, x.u.NombreUsuario)))
            .ToListAsync(cancellationToken);

        return new PaginadoResponse<VerificacionPendienteDto>(items, query.Pagina, query.Tamano, total);
    }

    public async Task<DetalleVerificacionDto?> ObtenerDetalleAsync(
        Guid solicitudId,
        CancellationToken cancellationToken = default)
    {
        var detalle = await (
                from s in _dbContext.SolicitudesVerificacion.AsNoTracking()
                join p in _dbContext.Publicaciones.AsNoTracking() on s.PublicacionId equals p.Id
                join u in _dbContext.Users.AsNoTracking() on p.VendedorId equals u.Id
                where s.Id == solicitudId
                select new
                {
                    s.Id,
                    PublicacionId = p.Id,
                    p.Titulo,
                    p.Descripcion,
                    p.TipoCondicion,
                    p.CondicionDeclarada,
                    s.Estado,
                    s.CreadoEn,
                    VendedorId = u.Id,
                    u.NombreUsuario,
                    Fotos = p.Fotos
                        .OrderBy(f => f.Orden)
                        .Select(f => new FotoVerificacionDto(f.Url, f.EsReverso, f.Orden))
                        .ToList()
                })
            .FirstOrDefaultAsync(cancellationToken);

        return detalle is null
            ? null
            : new DetalleVerificacionDto(
                detalle.Id,
                detalle.PublicacionId,
                detalle.Titulo,
                detalle.Descripcion,
                detalle.TipoCondicion,
                detalle.CondicionDeclarada,
                detalle.Estado.ToString(),
                detalle.CreadoEn,
                new VendedorVerificacionDto(detalle.VendedorId, detalle.NombreUsuario),
                detalle.Fotos);
    }
}
