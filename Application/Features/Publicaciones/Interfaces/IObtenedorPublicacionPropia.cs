using Core.Entities;

namespace Application.Features.Publicaciones.Interfaces;

public interface IObtenedorPublicacionPropia
{
    /// <summary>
    /// Publicación con seguimiento del usuario autenticado. 404 si no existe o está eliminada; 403 si es de otro.
    /// </summary>
    Task<Publicacion> ObtenerAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
