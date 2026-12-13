using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ConversacionesReadRepository : IConversacionesReadRepository
{
    private readonly AppDbContext _dbContext;

    public ConversacionesReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ConversacionDto>> ListarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        await Proyectar(DelUsuario(usuarioId), usuarioId)
            .ToListAsync(cancellationToken);

    public Task<ConversacionDto?> ObtenerAsync(
        Guid conversacionId,
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        Proyectar(DelUsuario(usuarioId).Where(c => c.Id == conversacionId), usuarioId)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> EsParticipanteAsync(
        Guid conversacionId,
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        DelUsuario(usuarioId).AnyAsync(c => c.Id == conversacionId, cancellationToken);

    public async Task<IReadOnlyList<MensajeDto>> ListarMensajesAsync(
        Guid conversacionId,
        int limite,
        CancellationToken cancellationToken = default)
    {
        var recientes = await _dbContext.Mensajes
            .AsNoTracking()
            .Where(m => m.ConversacionId == conversacionId)
            .OrderByDescending(m => m.EnviadoEn)
            .ThenByDescending(m => m.Id)
            .Take(limite)
            .Select(m => new MensajeDto(
                m.Id, m.ConversacionId, m.AutorId, m.Texto, m.FotoUrl, null, m.EnviadoEn, m.MarcadoRiesgo))
            .ToListAsync(cancellationToken);

        recientes.Reverse();
        return recientes;
    }

    private IQueryable<Conversacion> DelUsuario(Guid usuarioId) =>
        _dbContext.Conversaciones
            .AsNoTracking()
            .Where(c => c.CompradorId == usuarioId || c.VendedorId == usuarioId);

    /// <summary>
    /// El interlocutor es el otro participante; noLeidos cuenta los mensajes del otro sin leer;
    /// los bloqueos (HU-07.3) se miran en las dos direcciones.
    /// </summary>
    private IQueryable<ConversacionDto> Proyectar(IQueryable<Conversacion> conversaciones, Guid usuarioId) =>
        from c in conversaciones
        join p in _dbContext.Publicaciones.AsNoTracking() on c.PublicacionId equals p.Id
        join u in _dbContext.Users.AsNoTracking()
            on (c.CompradorId == usuarioId ? c.VendedorId : c.CompradorId) equals u.Id
        orderby (c.UltimoMensajeEn ?? c.CreadoEn) descending, c.Id
        select new ConversacionDto(
            c.Id,
            new PublicacionConversacionDto(
                p.Id,
                p.Titulo,
                p.Fotos.OrderBy(f => f.Orden).Select(f => f.Url).FirstOrDefault(),
                p.Precio),
            new InterlocutorDto(u.Id, u.NombreUsuario),
            _dbContext.Mensajes
                .Where(m => m.ConversacionId == c.Id)
                .OrderByDescending(m => m.EnviadoEn)
                .ThenByDescending(m => m.Id)
                .Select(m => new UltimoMensajeDto(m.Texto, m.FotoUrl != null, m.EnviadoEn))
                .FirstOrDefault(),
            _dbContext.Mensajes.Count(m =>
                m.ConversacionId == c.Id && m.AutorId != usuarioId && m.LeidoEn == null),
            _dbContext.Bloqueos.Any(b => b.UsuarioId == usuarioId && b.BloqueadoId == u.Id),
            _dbContext.Bloqueos.Any(b => b.UsuarioId == u.Id && b.BloqueadoId == usuarioId));
}
