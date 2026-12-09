using Application.Features.Publicaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;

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
}
