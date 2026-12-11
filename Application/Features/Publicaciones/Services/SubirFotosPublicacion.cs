using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Validators;
using Application.Features.Publicaciones.Interfaces;
using CardZone.Contracts.Publicaciones;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.Publicaciones.Services;

/// <summary>
/// HU-02.2: valida todas las fotos, las redimensiona a 1600 px y las sube a publicaciones/{usuarioId} en orden.
/// Todo o nada: si una es inválida no se sube ninguna; si falla una subida se borran las ya subidas.
/// </summary>
public class SubirFotosPublicacion : ISubirFotosPublicacion
{
    public const int MaximoFotos = 4;
    private const string CampoArchivos = "Archivos";

    private readonly ICurrentUserService _currentUser;
    private readonly IProcesadorImagenes _procesadorImagenes;
    private readonly IAlmacenamientoArchivos _almacenamiento;

    public SubirFotosPublicacion(
        ICurrentUserService currentUser,
        IProcesadorImagenes procesadorImagenes,
        IAlmacenamientoArchivos almacenamiento)
    {
        _currentUser = currentUser;
        _procesadorImagenes = procesadorImagenes;
        _almacenamiento = almacenamiento;
    }

    public async Task<FotosSubidasResponse> EjecutarAsync(
        IReadOnlyList<ArchivoSubido> archivos,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        Validar(archivos);

        var carpeta = $"publicaciones/{usuarioId}";
        var subidas = new List<FotoSubidaDto>(archivos.Count);

        try
        {
            for (var i = 0; i < archivos.Count; i++)
            {
                var archivo = archivos[i];
                await using var imagen = await _procesadorImagenes.ProcesarAsync(
                    archivo.Contenido, UsoImagen.Publicacion, cancellationToken);

                var url = await _almacenamiento.SubirArchivoAsync(
                    imagen.Contenido,
                    Path.ChangeExtension(archivo.NombreArchivo, imagen.Extension),
                    imagen.ContentType,
                    carpeta,
                    cancellationToken);

                subidas.Add(new FotoSubidaDto((short)(i + 1), url));
            }
        }
        catch
        {
            // Compensación: no dejar en el almacenamiento fotos de una subida incompleta.
            foreach (var subida in subidas)
                await _almacenamiento.EliminarArchivoAsync(subida.Url, CancellationToken.None);
            throw;
        }

        return new FotosSubidasResponse(subidas);
    }

    /// <summary>Valida cantidad y cada archivo antes de subir nada; los errores indican el índice y el nombre.</summary>
    private static void Validar(IReadOnlyList<ArchivoSubido> archivos)
    {
        if (archivos.Count is 0 or > MaximoFotos)
        {
            throw new ValidationException(
            [
                new ValidationFailure(CampoArchivos, $"Debes enviar entre 1 y {MaximoFotos} fotos en el campo 'archivos'.")
            ]);
        }

        var errores = archivos
            .Select((archivo, i) => (archivo, i, error: ValidadorArchivoImagen.Validar(
                archivo.Contenido, archivo.NombreArchivo, archivo.ContentType, archivo.TamanoBytes)))
            .Where(x => x.error is not null)
            .Select(x => new ValidationFailure($"{CampoArchivos}[{x.i}]", $"{x.archivo.NombreArchivo}: {x.error}"))
            .ToList();

        if (errores.Count > 0)
            throw new ValidationException(errores);
    }
}
