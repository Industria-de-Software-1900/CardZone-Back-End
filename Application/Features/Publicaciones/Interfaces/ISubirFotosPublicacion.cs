using Application.Common.DTOs;
using CardZone.Contracts.Publicaciones;

namespace Application.Features.Publicaciones.Interfaces;

public interface ISubirFotosPublicacion
{
    Task<FotosSubidasResponse> EjecutarAsync(
        IReadOnlyList<ArchivoSubido> archivos,
        CancellationToken cancellationToken = default);
}
