namespace Application.Features.Deseos.Interfaces;

public interface IAgregarDeseo
{
    Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
