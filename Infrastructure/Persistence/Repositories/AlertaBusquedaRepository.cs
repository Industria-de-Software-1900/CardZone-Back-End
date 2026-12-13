using Application.Features.Alertas.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class AlertaBusquedaRepository : IAlertaBusquedaRepository
{
    private readonly AppDbContext _dbContext;

    public AlertaBusquedaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> ContarActivasAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.AlertasBusqueda.CountAsync(a => a.UsuarioId == usuarioId && a.Activa, cancellationToken);

    public async Task<IReadOnlyList<AlertaBusqueda>> ListarAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        await _dbContext.AlertasBusqueda
            .AsNoTracking()
            .Where(a => a.UsuarioId == usuarioId)
            .OrderByDescending(a => a.CreadoEn)
            .ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);

    public Task<AlertaBusqueda?> ObtenerPropiaAsync(Guid alertaId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.AlertasBusqueda.FirstOrDefaultAsync(a => a.Id == alertaId && a.UsuarioId == usuarioId, cancellationToken);

    public void Agregar(AlertaBusqueda alerta) => _dbContext.AlertasBusqueda.Add(alerta);

    public void Eliminar(AlertaBusqueda alerta) => _dbContext.AlertasBusqueda.Remove(alerta);
}
