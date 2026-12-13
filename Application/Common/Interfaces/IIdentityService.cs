using System;

namespace Application.Common.Interfaces;

public record UsuarioAutenticadoDto(
    Guid Id,
    string NombreUsuario,
    string Correo,
    IReadOnlyList<string> Roles,
    string? FotoUrl = null
);

public interface IIdentityService
{
    Task<bool> ExisteNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default);
    Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default);
    Task<bool> ExisteTelefonoAsync(string telefono, CancellationToken cancellationToken = default);
    Task<(bool Exitoso, Guid UsuarioId, IReadOnlyList<string> Errores)> CrearUsuarioConRolAsync(
        string nombreUsuario,
        string correo,
        string contrasena,
        string ciudad,
        string? telefono,
        string rol,
        CancellationToken cancellationToken = default);

    Task<UsuarioAutenticadoDto?> AutenticarAsync(
        string usuarioCorreo,
        string contrasena,
        CancellationToken cancellationToken = default);

    
    Task<UsuarioAutenticadoDto?> ObtenerPorIdAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task<(bool UsuarioExiste, string NombreUsuario, string TokenCodificado)> GenerarTokenRestablecimientoAsync(
        string correo,
        CancellationToken cancellationToken = default
    );

    Task<(bool Exitoso, Guid UsuarioId, IReadOnlyList<string> Errores)> RestablecerContrasenaAsync(
        string correo,
        string tokenCodificado,
        string nuevaContrasena,
        CancellationToken cancellationToken = default
    );
}
