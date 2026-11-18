using System;

namespace Application.Common.Interfaces;

public interface IIdentityService
{
    Task<bool> ExisteNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default);
    Task<bool> ExisteCorreoAsync(string Correo, CancellationToken cancellationToken = default);
    Task<(bool Exitoso, Guid UsuarioId, IReadOnlyList<string> Errores)> CrearUsuarioConRolAsync(
        string nombreUsuario,
        string correo,
        string contrasena,
        string ciudad,
        string rol,
        CancellationToken cancellationToken = default);
}
