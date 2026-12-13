using Application.Features.Ofertas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class OfertaRepository : IOfertaRepository
{
    private readonly AppDbContext _dbContext;

    public OfertaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // FOR UPDATE serializa las acciones concurrentes sobre la misma conversación (aceptar vs. contraofertar).
    public Task<Conversacion?> BloquearConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Conversaciones
            .FromSql($"SELECT * FROM conversacion WHERE id = {conversacionId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Oferta>> ListarPorConversacionAsync(
        Guid conversacionId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Ofertas
            .Where(o => o.ConversacionId == conversacionId)
            .OrderBy(o => o.CreadaEn)
            .ToListAsync(cancellationToken);

    public void Agregar(Oferta oferta) => _dbContext.Ofertas.Add(oferta);
}
