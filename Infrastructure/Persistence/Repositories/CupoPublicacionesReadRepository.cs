using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class CupoPublicacionesReadRepository : ICupoPublicacionesReadRepository
{
    private readonly AppDbContext _dbContext;

    public CupoPublicacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CupoPublicacionesDto?> ObtenerCupoAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var estadosQueCuentan = EstadosPublicacion.CuentanParaLimite.ToList();

        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new CupoPublicacionesDto(
                u.Plan,
                _dbContext.Publicaciones.Count(p => p.VendedorId == u.Id
                                                 && p.EliminadoEn == null
                                                 && estadosQueCuentan.Contains(p.Estado))))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
