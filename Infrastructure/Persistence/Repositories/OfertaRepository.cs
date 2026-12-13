using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

/// <summary>HU-07.2: ofertas y conversaciones; la conversación se bloquea (FOR UPDATE) para responder en orden.</summary>
public class OfertaRepository : IOfertaRepository
{
    private readonly AppDbContext _dbContext;

    public OfertaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PublicacionParaOferta?> ObtenerPublicacionAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var fila = await _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id == publicacionId)
            .Select(p => new
            {
                p.Id,
                p.VendedorId,
                p.Titulo,
                FotoUrl = p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                p.Precio,
                p.Estado,
                p.Modalidad,
                Eliminada = p.EliminadoEn != null,
                p.MetodosPago,
                p.TipoEntrega
            })
            .FirstOrDefaultAsync(cancellationToken);

        return fila is null
            ? null
            : new PublicacionParaOferta(
                fila.Id, fila.VendedorId, fila.Titulo, fila.FotoUrl, fila.Precio, fila.Estado, fila.Modalidad,
                fila.Eliminada, fila.MetodosPago, fila.TipoEntrega);
    }

    public Task<Conversacion?> ObtenerConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Conversaciones.FirstOrDefaultAsync(c => c.Id == conversacionId, cancellationToken);

    public async Task<Conversacion> AbrirConversacionAsync(Conversacion nueva, CancellationToken cancellationToken = default)
    {
        // Si otra solicitud la está creando, el INSERT espera a que termine y no hace nada (uq_conversacion_publicacion_comprador).
        await _dbContext.Database.ExecuteSqlAsync($"""
            INSERT INTO conversacion (id, publicacion_id, comprador_id, vendedor_id, creado_en)
            VALUES ({nueva.Id}, {nueva.PublicacionId}, {nueva.CompradorId}, {nueva.VendedorId}, {nueva.CreadoEn})
            ON CONFLICT (publicacion_id, comprador_id) DO NOTHING
            """, cancellationToken);

        return await _dbContext.Conversaciones.FirstAsync(
            c => c.PublicacionId == nueva.PublicacionId && c.CompradorId == nueva.CompradorId, cancellationToken);
    }

    public async Task BloquearConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        await _dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM conversacion WHERE id = {conversacionId} FOR UPDATE", cancellationToken);

    public async Task<IReadOnlyList<Oferta>> ListarDeConversacionAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        await _dbContext.Ofertas
            .Where(o => o.ConversacionId == conversacionId)
            .OrderBy(o => o.CreadaEn)
            .ToListAsync(cancellationToken);

    public Task<Guid?> ObtenerConversacionIdDeOfertaAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        _dbContext.Ofertas
            .Where(o => o.Id == ofertaId)
            .Select(o => (Guid?)o.ConversacionId)
            .FirstOrDefaultAsync(cancellationToken);

    public void Agregar(Oferta oferta) => _dbContext.Ofertas.Add(oferta);

    public async Task<IReadOnlyDictionary<Guid, Guid>> ObtenerPedidosDeOfertasAsync(
        IReadOnlyCollection<Guid> ofertaIds, CancellationToken cancellationToken = default)
    {
        if (ofertaIds.Count == 0)
            return new Dictionary<Guid, Guid>();

        return await _dbContext.Pedidos
            .AsNoTracking()
            .Where(p => p.OfertaId != null && ofertaIds.Contains(p.OfertaId.Value))
            .ToDictionaryAsync(p => p.OfertaId!.Value, p => p.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<Oferta>> ListarPendientesAntesDeAsync(
        DateTimeOffset limite, int maximo, CancellationToken cancellationToken = default) =>
        await _dbContext.Ofertas
            .Where(o => o.Estado == EstadosOferta.Pendiente && o.CreadaEn <= limite)
            .OrderBy(o => o.CreadaEn)
            .Take(maximo)
            .ToListAsync(cancellationToken);
}
