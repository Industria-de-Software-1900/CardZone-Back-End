using Application.Common.Interfaces;
using Core.Enums;
using Core.Exceptions;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CardZone.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<bool> ExisteNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default)
    {
        var normalizado = _userManager.NormalizeName(nombreUsuario);
        return await _userManager.Users
            .AnyAsync(u => u.NormalizedUserName == normalizado || u.NombreUsuario == nombreUsuario, cancellationToken);
    }

    public async Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        var normalizado = _userManager.NormalizeEmail(correo);
        return await _userManager.Users
            .AnyAsync(u => u.NormalizedEmail == normalizado, cancellationToken);
    }

    public async Task<bool> ExisteTelefonoAsync(string telefono, CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .AnyAsync(u => u.PhoneNumber == telefono, cancellationToken);
    }

    public async Task<(bool Exitoso, Guid UsuarioId, IReadOnlyList<string> Errores)> CrearUsuarioConRolAsync(
        string nombreUsuario,
        string correo,
        string contrasena,
        string ciudad,
        string? telefono,
        string rol,
        CancellationToken cancellationToken = default)
    {
        var nuevoUsuario = new ApplicationUser
        {
            NombreUsuario = nombreUsuario,
            UserName = nombreUsuario,
            Email = correo,
            Ciudad = ciudad,
            PhoneNumber = telefono,
            Plan = PlanUsuario.Gratis,
            FechaRegistro = DateTimeOffset.UtcNow
        };

        var resultadoUsuario = await _userManager.CreateAsync(nuevoUsuario, contrasena);
        if (!resultadoUsuario.Succeeded)
        {
            return (false, Guid.Empty, resultadoUsuario.Errors.Select(e => e.Description).ToList());
        }

        var resultadoRol = await _userManager.AddToRoleAsync(nuevoUsuario, rol);
        if (!resultadoRol.Succeeded)
        {
            return (false, Guid.Empty, resultadoRol.Errors.Select(e => e.Description).ToList());
        }

        return (true, nuevoUsuario.Id, Array.Empty<string>());
    }

        public async Task<UsuarioAutenticadoDto?> AutenticarAsync(
        string usuarioOCorreo,
        string contrasena,
        CancellationToken cancellationToken = default)
    {
        var normalizadoEmail = _userManager.NormalizeEmail(usuarioOCorreo);
        var normalizadoUser = _userManager.NormalizeName(usuarioOCorreo);

        var usuario = await _userManager.Users.FirstOrDefaultAsync(
            u => u.NormalizedEmail == normalizadoEmail
            || u.NormalizedUserName == normalizadoUser
            || u.NombreUsuario == usuarioOCorreo,
            cancellationToken);

        if (usuario is null)
        {
            return null;
        }

        // Si la cuenta está bloqueada (15 min tras 5 intentos fallidos), rechaza sin validar contraseña
        if (await _userManager.IsLockedOutAsync(usuario))
        {
            return null;
        }

        var passwordValido = await _userManager.CheckPasswordAsync(usuario, contrasena);
        if (!passwordValido)
        {
            await _userManager.AccessFailedAsync(usuario);
            return null;
        }

        if (usuario.AccessFailedCount > 0)
        {
            await _userManager.ResetAccessFailedCountAsync(usuario);
        }
        if (await _userManager.IsLockedOutAsync(usuario))
        {
            var finBloqueo = await _userManager.GetLockoutEndDateAsync(usuario);
            var segundos = finBloqueo.HasValue
                ? Math.Max(1, (int)Math.Ceiling((finBloqueo.Value - DateTimeOffset.UtcNow).TotalSeconds))
                : 900;

            throw new AccountLockedException(segundos);
        }

        var roles = await _userManager.GetRolesAsync(usuario);

        return new UsuarioAutenticadoDto(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Email!,
            roles.ToList()
        );
    }

    public async Task<UsuarioAutenticadoDto?> ObtenerPorIdAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);

        if (usuario is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(usuario);

        return new UsuarioAutenticadoDto(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Email!,
            roles.ToList()
        );
    }

    

}