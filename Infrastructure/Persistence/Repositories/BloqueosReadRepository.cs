using Application.Features.Bloqueos.DTOs;
using Application.Features.Bloqueos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class BloqueosReadRepository : IBloqueosReadRepository
{
    private readonly AppDbContext _dbContext;

    public BloqueosReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<UsuarioBloqueadoDto>> ListarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        await (
                from b in _dbContext.Bloqueos.AsNoTracking()
                join u in _dbContext.Users.AsNoTracking() on b.BloqueadoId equals u.Id
                where b.UsuarioId == usuarioId
                orderby b.CreadoEn descending, u.NombreUsuario
                select new UsuarioBloqueadoDto(u.Id, u.NombreUsuario, b.CreadoEn))
            .ToListAsync(cancellationToken);
}
