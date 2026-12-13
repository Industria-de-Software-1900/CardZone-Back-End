namespace Application.Features.Bloqueos.Interfaces;

/// <summary>Guarda común del chat: lanza USUARIO_BLOQUEADO (422) si hay un bloqueo entre los dos usuarios.</summary>
public interface IVerificadorBloqueo
{
    Task ValidarSinBloqueoAsync(Guid usuarioA, Guid usuarioB, CancellationToken cancellationToken = default);
}
