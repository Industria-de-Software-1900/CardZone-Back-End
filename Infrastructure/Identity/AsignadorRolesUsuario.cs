using Application.Common.Interfaces;
using Core.Exceptions;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace CardZone.Infrastructure.Identity;

public class AsignadorRolesUsuario : IAsignadorRolesUsuario
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AsignadorRolesUsuario(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task AgregarRolAsync(Guid usuarioId, string rol, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var usuario = await _userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw new NotFoundException($"No se encontró el usuario con identificador '{usuarioId}'.");

        if (await _userManager.IsInRoleAsync(usuario, rol))
            return;

        var resultado = await _userManager.AddToRoleAsync(usuario, rol);
        if (!resultado.Succeeded)
            throw new InvalidOperationException(
                $"No se pudo asignar el rol '{rol}': {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
    }
}
