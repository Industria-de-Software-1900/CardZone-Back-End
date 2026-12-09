namespace Application.Features.Publicaciones.Interfaces;

public interface IReactivarPublicacion
{
    Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
