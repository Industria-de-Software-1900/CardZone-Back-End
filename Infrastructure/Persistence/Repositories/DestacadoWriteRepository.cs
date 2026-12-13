using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class DestacadoWriteRepository : IDestacadoWriteRepository
{
    private readonly AppDbContext _dbContext;

    public DestacadoWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Transaccion?> ObtenerTransaccionAsync(Guid transaccionId, CancellationToken cancellationToken = default) =>
        _dbContext.Transacciones.FirstOrDefaultAsync(t => t.Id == transaccionId, cancellationToken);

    public Task<Destacado?> ObtenerPorTransaccionAsync(Guid transaccionId, CancellationToken cancellationToken = default) =>
        _dbContext.Destacados.FirstOrDefaultAsync(d => d.TransaccionId == transaccionId, cancellationToken);

    public async Task<int> ObtenerDiasPaqueteAsync(short paqueteId, CancellationToken cancellationToken = default) =>
        await _dbContext.PaquetesDestacado
            .Where(p => p.Id == paqueteId)
            .Select(p => (int)p.Dias)
            .FirstAsync(cancellationToken);

    public Task<bool> ExisteActivoAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Destacados.AnyAsync(
            d => d.PublicacionId == publicacionId && d.Estado == EstadosDestacado.Activo, cancellationToken);
}
