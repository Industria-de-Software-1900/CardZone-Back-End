using Application.Features.Dispositivos.DTOs;

namespace Application.Features.Dispositivos.Interfaces;

public interface IGestionarDispositivos
{
    /// <summary>Registra el token del teléfono para el usuario actual. Idempotente: repetirlo solo actualiza la fecha.</summary>
    Task RegistrarAsync(RegistrarDispositivoRequest request, CancellationToken cancellationToken = default);

    /// <summary>Quita el token del usuario actual. Idempotente: un token ajeno o inexistente no hace nada.</summary>
    Task QuitarAsync(QuitarDispositivoRequest request, CancellationToken cancellationToken = default);
}
