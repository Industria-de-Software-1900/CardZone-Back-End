using System;
using Application.Features.Usuarios.Interfaces;
using Core.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Identity;

public class PerfilUsuarioWriteService : IPerfilUsuarioWriteService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public PerfilUsuarioWriteService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<(bool Exitoso, string? Error)> ActualizarDatosBasicosAsync(
        Guid usuarioId,
        string nombreUsuario,
        string ciudad,
        string? descripcion,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el usuario autenticado.");

        if (!string.Equals(usuario.NombreUsuario, nombreUsuario, StringComparison.Ordinal))
        {
            var normalizado = _userManager.NormalizeName(nombreUsuario);
            var yaExiste = await _userManager.Users
                .AnyAsync(u => u.Id != usuarioId
                            && (u.NormalizedUserName == normalizado || u.NombreUsuario == nombreUsuario),
                          cancellationToken);

            if (yaExiste)
            {
                return (false, $"El nombre de usuario '{nombreUsuario}' ya está en uso.");
            }

            usuario.NombreUsuario = nombreUsuario;
            usuario.UserName = nombreUsuario;
            usuario.NormalizedUserName = normalizado;
        }

        usuario.Ciudad = ciudad;
        usuario.Descripcion = descripcion;

        var resultado = await _userManager.UpdateAsync(usuario);
        if (!resultado.Succeeded)
        {
            var mensaje = resultado.Errors.FirstOrDefault()?.Description
                ?? "No se pudieron guardar los cambios del perfil.";
            return (false, mensaje);
        }

        return (true, null);
    }

    public async Task<string?> ObtenerFotoActualAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => u.FotoUrl)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task ActualizarFotoUrlAsync(
        Guid usuarioId,
        string nuevaFotoUrl,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken)
            ?? throw new NotFoundException("No se encontró el usuario autenticado.");

        usuario.FotoUrl = nuevaFotoUrl;

        var resultado = await _userManager.UpdateAsync(usuario);
        if (!resultado.Succeeded)
        {
            throw new DomainException("No se pudo actualizar la URL de la foto de perfil.");
        }
    }
}
