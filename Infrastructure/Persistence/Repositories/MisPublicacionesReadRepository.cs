using Application.Common.DTOs;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Verificaciones.Services;
using CardZone.Infrastructure.Persistence;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class MisPublicacionesReadRepository : IMisPublicacionesReadRepository
{
    private readonly AppDbContext _dbContext;

    public MisPublicacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<MiPublicacionResumenDto>> ListarAsync(
        Guid vendedorId,
        MisPublicacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        var publicaciones = _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.VendedorId == vendedorId && p.EliminadoEn == null);

        if (query.Estado is not null)
            publicaciones = publicaciones.Where(p => p.Estado == query.Estado);

        var total = await publicaciones.CountAsync(cancellationToken);

        var filas = await publicaciones
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .Skip((query.Pagina - 1) * query.TamanoPagina)
            .Take(query.TamanoPagina)
            .Select(p => new
            {
                p.Id,
                p.Titulo,
                p.Precio,
                p.Modalidad,
                p.Estado,
                p.CondicionDeclarada,
                FotoPrincipal = p.Fotos
                    .OrderBy(f => f.Orden)
                    .Select(f => f.Url)
                    .FirstOrDefault(),
                p.Vistas,
                p.CreadoEn,
                p.ActualizadoEn,
                // HU-04.2: la última solicitud de verificación (no cancelada) y su reporte, si lo tiene.
                UltimaVerificacion = _dbContext.SolicitudesVerificacion
                    .Where(s => s.PublicacionId == p.Id && s.Estado != EstadoSolicitudVerificacion.Cancelada)
                    .OrderByDescending(s => s.CreadoEn)
                    .ThenBy(s => s.ResueltoEn != null) // empate: la abierta es la vigente
                    .Select(s => new
                    {
                        s.Estado,
                        Autenticidad = _dbContext.ReportesVerificacion
                            .Where(r => r.SolicitudId == s.Id)
                            .Select(r => (Autenticidad?)r.Autenticidad)
                            .FirstOrDefault(),
                        Notas = _dbContext.ReportesVerificacion
                            .Where(r => r.SolicitudId == s.Id)
                            .Select(r => r.Notas)
                            .FirstOrDefault()
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var items = filas
            .Select(f => new MiPublicacionResumenDto(
                f.Id,
                f.Titulo,
                f.Precio,
                f.Modalidad,
                f.Estado,
                f.CondicionDeclarada,
                f.FotoPrincipal,
                f.Vistas,
                f.CreadoEn,
                f.ActualizadoEn,
                f.UltimaVerificacion is null
                    ? null
                    : MapeoEstadoVerificacion.Desde(
                        f.UltimaVerificacion.Estado, f.UltimaVerificacion.Autenticidad, f.UltimaVerificacion.Notas)))
            .ToList();

        return new PaginadoResponse<MiPublicacionResumenDto>(items, query.Pagina, query.TamanoPagina, total);
    }
}
