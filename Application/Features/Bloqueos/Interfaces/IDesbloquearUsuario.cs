namespace Application.Features.Bloqueos.Interfaces;

public interface IDesbloquearUsuario
{
    Task EjecutarAsync(Guid usuarioId, CancellationToken cancellationToken = default);
}
