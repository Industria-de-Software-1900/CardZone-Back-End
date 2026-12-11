using System;
using Application.Common.Interfaces;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using Application.Features.Usuarios.Validators;

namespace Application.Features.Usuarios.Services;

public class ActualizarFotoPerfil: IActualizarFotoPerfil
{
    private const string CarpetaPerfiles = "perfiles";

    private readonly ICurrentUserService _currentUser;
    private readonly IValidadorImagenPerfil _validadorImagen;
    private readonly IProcesadorImagenes _procesadorImagenes;
    private readonly IAlmacenamientoArchivos _almacenamiento;
    private readonly IPerfilUsuarioWriteService _writeService;

    public ActualizarFotoPerfil(
        ICurrentUserService currentUser,
        IValidadorImagenPerfil validadorImagen,
        IProcesadorImagenes procesadorImagenes,
        IAlmacenamientoArchivos almacenamiento,
        IPerfilUsuarioWriteService writeService)
    {
        _currentUser = currentUser;
        _validadorImagen = validadorImagen;
        _procesadorImagenes = procesadorImagenes;
        _almacenamiento = almacenamiento;
        _writeService = writeService;
    }

    public async Task<ActualizarFotoPerfilResponse> EjecutarAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        long tamanoBytes,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        _validadorImagen.Validar(contenido, nombreArchivo, contentType, tamanoBytes);

        var fotoAnteriorUrl = await _writeService.ObtenerFotoActualAsync(usuarioId, cancellationToken);

        await using var imagen = await _procesadorImagenes.ProcesarAsync(contenido, UsoImagen.Perfil, cancellationToken);

        // Clave final: perfiles/{usuarioId}/{guid}{ext}; la extensión es la del formato procesado.
        var nuevaFotoUrl = await _almacenamiento.SubirArchivoAsync(
            imagen.Contenido,
            Path.ChangeExtension(nombreArchivo, imagen.Extension),
            imagen.ContentType,
            $"{CarpetaPerfiles}/{usuarioId}",
            cancellationToken);

        try
        {
            await _writeService.ActualizarFotoUrlAsync(usuarioId, nuevaFotoUrl, cancellationToken);
        }
        catch
        {
            // Compensación: si falla la actualización en BD, borra la recién subida
            await _almacenamiento.EliminarArchivoAsync(nuevaFotoUrl, cancellationToken);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(fotoAnteriorUrl)
            && !string.Equals(fotoAnteriorUrl, nuevaFotoUrl, StringComparison.OrdinalIgnoreCase))
        {
            await _almacenamiento.EliminarArchivoAsync(fotoAnteriorUrl, cancellationToken);
        }

        return new ActualizarFotoPerfilResponse(nuevaFotoUrl);
    }
}
