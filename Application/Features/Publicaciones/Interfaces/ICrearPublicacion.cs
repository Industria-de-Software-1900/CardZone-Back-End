using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface ICrearPublicacion
{
    Task<CrearPublicacionResponse> EjecutarAsync(CrearPublicacionRequest request, CancellationToken cancellationToken = default);
}
