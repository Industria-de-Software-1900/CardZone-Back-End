namespace Application.Features.Publicaciones.Interfaces;

public interface IPausarPublicacion
{
    Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
