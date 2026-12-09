using Core.Entities;

namespace Application.Features.Publicaciones.Interfaces;

public interface IPublicacionWriteRepository
{
    /// <summary>Agrega la publicación con su detalle y fotos; se persiste con IUnitOfWork.SaveChangesAsync.</summary>
    void Agregar(Publicacion publicacion);
}
