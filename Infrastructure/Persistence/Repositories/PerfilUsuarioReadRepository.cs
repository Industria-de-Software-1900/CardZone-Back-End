using System.Linq;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PerfilUsuarioReadRepository : IPerfilUsuarioReadRepository
{
    private readonly AppDbContext _dbContext;

    public PerfilUsuarioReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PerfilPublicoResponse?> ObtenerPerfilPublicoAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new PerfilPublicoResponse(
                u.Id,
                u.NombreUsuario,
                u.FotoUrl,
                u.Ciudad,
                u.Descripcion,
                u.Plan.ToString(),
                u.FechaRegistro,
                u.PromedioVendedor,
                u.PromedioComprador,
                u.VentasCompletadas,
                u.CorreoVerificado,
                u.TelefonoVerificado,
                u.IdentidadVerificada,
                _dbContext.Publicaciones
                    .Where(p => p.VendedorId == u.Id
                             && p.Estado == "Activa"
                             && p.EliminadoEn == null)
                    .OrderByDescending(p => p.CreadoEn)
                    .Select(p => new AnuncioActivoResumenDto(
                        p.Id,
                        p.Titulo,
                        p.Precio,
                        p.Modalidad,
                        p.CondicionDeclarada,
                        p.CondicionVerificada,
                        p.Ciudad,
                        p.Fotos
                            .OrderBy(f => f.Orden)
                            .Select(f => f.Url)
                            .FirstOrDefault(),
                        p.CreadoEn
                    ))
                    .ToList()
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }
}