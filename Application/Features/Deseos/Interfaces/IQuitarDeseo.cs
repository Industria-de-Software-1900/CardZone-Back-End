namespace Application.Features.Deseos.Interfaces;

public interface IQuitarDeseo
{
    Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
