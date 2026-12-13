using Application.Features.Mensajes.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ConversacionRepository : IConversacionRepository
{
    private readonly AppDbContext _dbContext;

    public ConversacionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Conversacion?> ObtenerAsync(Guid conversacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Conversaciones.FirstOrDefaultAsync(c => c.Id == conversacionId, cancellationToken);

    public Task<Conversacion?> ObtenerPorPublicacionYCompradorAsync(
        Guid publicacionId, Guid compradorId, CancellationToken cancellationToken = default) =>
        _dbContext.Conversaciones.FirstOrDefaultAsync(
            c => c.PublicacionId == publicacionId && c.CompradorId == compradorId, cancellationToken);

    public void Agregar(Conversacion conversacion) => _dbContext.Conversaciones.Add(conversacion);
}
