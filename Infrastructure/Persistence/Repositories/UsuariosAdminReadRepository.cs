using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class UsuariosAdminReadRepository : IUsuariosAdminReadRepository
{
    private readonly AppDbContext _dbContext;

    public UsuariosAdminReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PaginadoResponse<UsuarioAdminDto>> ListarAsync(
        FiltroUsuariosAdmin filtro, CancellationToken cancellationToken = default)
    {
        var usuarios = _dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim().ToLower();
            usuarios = usuarios.Where(u => u.NombreUsuario.ToLower().Contains(texto) || u.Email!.ToLower().Contains(texto));
        }

        if (filtro.Rol is not null)
        {
            usuarios = usuarios.Where(u => _dbContext.UserRoles.Any(ur => ur.UserId == u.Id
                && _dbContext.Roles.Any(r => r.Id == ur.RoleId && r.Name == filtro.Rol)));
        }

        if (filtro.Plan is not null)
        {
            var plan = Enum.Parse<PlanUsuario>(filtro.Plan);
            usuarios = usuarios.Where(u => u.Plan == plan);
        }

        if (filtro.Desde.HasValue)
            usuarios = usuarios.Where(u => u.FechaRegistro >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue)
            usuarios = usuarios.Where(u => u.FechaRegistro < filtro.Hasta.Value);

        var (filas, total) = await usuarios
            .OrderByDescending(u => u.FechaRegistro)
            .ThenBy(u => u.Id)
            .Select(u => new
            {
                u.Id, u.NombreUsuario, u.Email, u.Ciudad, u.Plan, u.CorreoVerificado, u.TelefonoVerificado,
                u.IdentidadVerificada, u.FechaRegistro, u.LockoutEnd,
                Roles = _dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(_dbContext.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .OrderBy(nombre => nombre)
                    .ToList()
            })
            .PaginarAsync(filtro, cancellationToken);

        var items = filas.Select(u => new UsuarioAdminDto(
                u.Id, u.NombreUsuario, u.Email ?? string.Empty, u.Ciudad, u.Plan.ToString(), u.Roles,
                u.CorreoVerificado, u.TelefonoVerificado, u.IdentidadVerificada, u.FechaRegistro, u.LockoutEnd))
            .ToList();

        return new PaginadoResponse<UsuarioAdminDto>(items, filtro.Pagina, filtro.TamanoPagina, total);
    }
}
