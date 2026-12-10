namespace Application.Features.Publicaciones.Interfaces;

public interface IEliminarPublicacion
{
    Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
