using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IEditarPublicacion
{
    Task EjecutarAsync(Guid publicacionId, EditarPublicacionRequest request, CancellationToken cancellationToken = default);
}
