using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class OfertasReadRepository : IOfertasReadRepository
{
    private readonly AppDbContext _dbContext;

    public OfertasReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Guid?> ObtenerConversacionDeOfertaAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        _dbContext.Ofertas
            .AsNoTracking()
            .Where(o => o.Id == ofertaId)
            .Select(o => (Guid?)o.ConversacionId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ContextoOfertas?> ObtenerContextoAsync(Guid conversacionId, CancellationToken cancellationToken = default)
    {
        var cabecera = await (
            from c in _dbContext.Conversaciones.AsNoTracking()
            join p in _dbContext.Publicaciones.AsNoTracking() on c.PublicacionId equals p.Id
            where c.Id == conversacionId
            select new
            {
                c.Id,
                c.PublicacionId,
                c.CompradorId,
                c.VendedorId,
                p.Titulo,
                FotoUrl = p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                p.Precio
            }).FirstOrDefaultAsync(cancellationToken);

        if (cabecera is null)
            return null;

        var filas = await _dbContext.Ofertas
            .AsNoTracking()
            .Where(o => o.ConversacionId == conversacionId)
            .OrderBy(o => o.CreadaEn)
            .ToListAsync(cancellationToken);

        var ids = filas.Select(o => o.Id).ToList();
        var pedidos = ids.Count == 0
            ? new Dictionary<Guid, Guid>()
            : await _dbContext.Pedidos
                .AsNoTracking()
                .Where(p => p.OfertaId != null && ids.Contains(p.OfertaId.Value))
                .ToDictionaryAsync(p => p.OfertaId!.Value, p => p.Id, cancellationToken);

        return new ContextoOfertas(
            cabecera.Id, cabecera.PublicacionId, cabecera.CompradorId, cabecera.VendedorId,
            cabecera.Titulo, cabecera.FotoUrl, cabecera.Precio, filas, pedidos);
    }
}
