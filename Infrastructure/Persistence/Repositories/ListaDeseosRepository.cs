using Application.Features.Deseos.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ListaDeseosRepository : IListaDeseosRepository
{
    private readonly AppDbContext _dbContext;

    public ListaDeseosRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid?> ObtenerVendedorPublicacionVigenteAsync(
        Guid publicacionId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id == publicacionId && p.EliminadoEn == null)
            .Select(p => (Guid?)p.VendedorId)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> ExisteAsync(Guid usuarioId, Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Deseos.AnyAsync(d => d.UsuarioId == usuarioId && d.PublicacionId == publicacionId, cancellationToken);

    public void Agregar(ListaDeseo deseo) => _dbContext.Deseos.Add(deseo);

    public Task<ListaDeseo?> ObtenerAsync(Guid usuarioId, Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Deseos.FirstOrDefaultAsync(d => d.UsuarioId == usuarioId && d.PublicacionId == publicacionId, cancellationToken);

    public void Eliminar(ListaDeseo deseo) => _dbContext.Deseos.Remove(deseo);
}
