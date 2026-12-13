using Application.Features.Mensajes.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class MensajeRepository : IMensajeRepository
{
    private readonly AppDbContext _dbContext;

    public MensajeRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(Mensaje mensaje) => _dbContext.Mensajes.Add(mensaje);

    public Task<int> MarcarLeidosAsync(
        Guid conversacionId, Guid lectorId, DateTimeOffset ahora, CancellationToken cancellationToken = default) =>
        _dbContext.Mensajes
            .Where(m => m.ConversacionId == conversacionId && m.AutorId != lectorId && m.LeidoEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.LeidoEn, ahora), cancellationToken);
}
