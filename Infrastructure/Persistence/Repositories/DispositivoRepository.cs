using Application.Features.Notificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class DispositivoRepository : IDispositivoRepository
{
    private readonly AppDbContext _dbContext;

    public DispositivoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<DispositivoUsuario?> ObtenerPorTokenAsync(string token, CancellationToken cancellationToken = default) =>
        _dbContext.Dispositivos.FirstOrDefaultAsync(d => d.Token == token, cancellationToken);

    public void Agregar(DispositivoUsuario dispositivo) => _dbContext.Dispositivos.Add(dispositivo);

    public void Eliminar(DispositivoUsuario dispositivo) => _dbContext.Dispositivos.Remove(dispositivo);

    public async Task<IReadOnlyList<string>> ListarTokensAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _dbContext.Dispositivos
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .Select(d => d.Token)
            .ToListAsync(cancellationToken);

    public async Task EliminarTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken cancellationToken = default)
    {
        var lista = tokens.ToList();
        await _dbContext.Dispositivos
            .Where(d => lista.Contains(d.Token))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
