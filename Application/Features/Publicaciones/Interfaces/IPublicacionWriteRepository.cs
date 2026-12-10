using Core.Entities;

namespace Application.Features.Publicaciones.Interfaces;

public interface IPublicacionWriteRepository
{
    /// <summary>Agrega la publicación con su detalle y fotos; se persiste con IUnitOfWork.SaveChangesAsync.</summary>
    void Agregar(Publicacion publicacion);

    /// <summary>Carga la publicación con seguimiento, sus fotos y su detalle; null si no existe.</summary>
    Task<Publicacion?> ObtenerConDetalleAsync(Guid id, CancellationToken cancellationToken = default);

    void AgregarFoto(FotoPublicacion foto);

    void EliminarFoto(FotoPublicacion foto);
}
