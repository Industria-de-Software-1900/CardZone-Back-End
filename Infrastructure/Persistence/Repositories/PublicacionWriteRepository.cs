using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PublicacionWriteRepository : IPublicacionWriteRepository
{
    private readonly AppDbContext _dbContext;

    public PublicacionWriteRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(Publicacion publicacion)
    {
        _dbContext.Publicaciones.Add(publicacion);
    }

    public async Task<Publicacion?> ObtenerConDetalleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Publicaciones
            .Include(p => p.Fotos)
            .Include(p => p.DetalleTcg)
            .Include(p => p.DetalleVideojuego)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public void AgregarFoto(FotoPublicacion foto)
    {
        _dbContext.FotosPublicacion.Add(foto);
    }

    public void EliminarFoto(FotoPublicacion foto)
    {
        _dbContext.FotosPublicacion.Remove(foto);
    }
}
