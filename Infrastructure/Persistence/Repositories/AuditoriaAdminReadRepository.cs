using System.Text.Json;
using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-15.1: auditoría por administrador y fecha (usa ix_accion_admin_admin_fecha).</summary>
public class AuditoriaAdminReadRepository : IAuditoriaAdminReadRepository
{
    private readonly AppDbContext _dbContext;

    public AuditoriaAdminReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<AccionAdminDto>> ListarAsync(
        FiltroAuditoriaAdmin filtro, CancellationToken cancellationToken = default)
    {
        var acciones = _dbContext.AccionesAdmin.AsNoTracking();

        if (filtro.AdminId.HasValue)
            acciones = acciones.Where(a => a.AdminId == filtro.AdminId.Value);
        if (filtro.Desde.HasValue)
            acciones = acciones.Where(a => a.Fecha >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue)
            acciones = acciones.Where(a => a.Fecha < filtro.Hasta.Value);

        var (filas, total) = await acciones
            .Join(_dbContext.Users, a => a.AdminId, u => u.Id, (a, u) => new { a, Admin = u.NombreUsuario })
            .OrderByDescending(x => x.a.Fecha)
            .ThenByDescending(x => x.a.Id)
            .PaginarAsync(filtro, cancellationToken);

        var items = filas.Select(x => new AccionAdminDto(
                x.a.Id, x.a.AdminId, x.Admin, x.a.Accion, x.a.Entidad, x.a.EntidadId,
                ComoJson(x.a.Antes), ComoJson(x.a.Despues), x.a.Ip?.ToString(), x.a.Fecha))
            .ToList();

        return new PaginadoResponse<AccionAdminDto>(items, filtro.Pagina, filtro.TamanoPagina, total);
    }

    private static JsonElement? ComoJson(string? json)
    {
        if (json is null)
            return null;
        using var documento = JsonDocument.Parse(json);
        return documento.RootElement.Clone();
    }
}
