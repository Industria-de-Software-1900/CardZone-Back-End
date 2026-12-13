using Core.Entities;

namespace Application.Features.Notificaciones.Interfaces;

public interface IDispositivoRepository
{
    /// <summary>Dispositivo con seguimiento; null si el token no está registrado.</summary>
    Task<DispositivoUsuario?> ObtenerPorTokenAsync(string token, CancellationToken cancellationToken = default);

    void Agregar(DispositivoUsuario dispositivo);

    void Eliminar(DispositivoUsuario dispositivo);

    Task<IReadOnlyList<string>> ListarTokensAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Borra ya mismo los tokens que Firebase rechazó como inválidos.</summary>
    Task EliminarTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken cancellationToken = default);
}
