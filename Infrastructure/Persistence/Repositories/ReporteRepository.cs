using Application.Features.Reportes.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Constants;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class ReporteRepository : IReporteRepository
{
    private readonly AppDbContext _dbContext;

    public ReporteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Guid?> ObtenerVendedorPublicacionVigenteAsync(Guid publicacionId, CancellationToken cancellationToken = default) =>
        _dbContext.Publicaciones
            .AsNoTracking()
            .Where(p => p.Id == publicacionId && p.EliminadoEn == null)
            .Select(p => (Guid?)p.VendedorId)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(u => u.Id == usuarioId, cancellationToken);

    public Task<bool> ExisteAbiertoAsync(
        Guid autorId, string tipoObjetivo, Guid objetivoId, CancellationToken cancellationToken = default) =>
        _dbContext.Reportes.AnyAsync(
            r => r.AutorId == autorId
              && r.TipoObjetivo == tipoObjetivo
              && r.ObjetivoId == objetivoId
              && r.Estado == EstadosReporte.Pendiente,
            cancellationToken);

    public void Agregar(Reporte reporte) => _dbContext.Reportes.Add(reporte);
}
