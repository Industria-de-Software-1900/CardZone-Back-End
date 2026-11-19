using Application.Common.Interfaces;
using Core.Enums;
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
}