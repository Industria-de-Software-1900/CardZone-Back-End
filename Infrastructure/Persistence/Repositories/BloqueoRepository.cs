using Application.Features.Bloqueos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class BloqueoRepository : IBloqueoRepository
{
    private readonly AppDbContext _dbContext;

    public BloqueoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Bloqueo?> ObtenerAsync(Guid usuarioId, Guid bloqueadoId, CancellationToken cancellationToken = default) =>
        _dbContext.Bloqueos.FirstOrDefaultAsync(
            b => b.UsuarioId == usuarioId && b.BloqueadoId == bloqueadoId, cancellationToken);

    public Task<bool> ExisteEntreAsync(Guid usuarioA, Guid usuarioB, CancellationToken cancellationToken = default) =>
        _dbContext.Bloqueos.AnyAsync(
            b => (b.UsuarioId == usuarioA && b.BloqueadoId == usuarioB) ||
                 (b.UsuarioId == usuarioB && b.BloqueadoId == usuarioA),
            cancellationToken);

    public Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(u => u.Id == usuarioId, cancellationToken);

    public void Agregar(Bloqueo bloqueo) => _dbContext.Bloqueos.Add(bloqueo);

    public void Eliminar(Bloqueo bloqueo) => _dbContext.Bloqueos.Remove(bloqueo);
}
