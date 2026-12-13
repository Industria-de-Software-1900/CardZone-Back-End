using Application.Common.Interfaces;
using Application.Common.Validators;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Mensajes.Services;

/// <summary>
/// HU-07.1: foto en el chat. Mismas reglas de archivo que la foto de perfil (máx. 5 MB, JPEG/PNG/WebP);
/// se procesa (EXIF fuera) y se guarda en chat/{conversacionId}/. Si falla el guardado, se borra la subida.
/// </summary>
public class EnviarMensajeFoto : IEnviarMensajeFoto
{
    private const string CarpetaChat = "chat";

    private readonly IConversacionRepository _conversaciones;
    private readonly IRegistradorMensajes _registrador;
    private readonly IProcesadorImagenes _procesador;
    private readonly IAlmacenamientoArchivos _almacenamiento;
    private readonly ICurrentUserService _currentUser;
    private readonly IVerificadorBloqueo _bloqueos;
    private readonly TimeProvider _timeProvider;

    public EnviarMensajeFoto(
        IConversacionRepository conversaciones,
        IRegistradorMensajes registrador,
        IProcesadorImagenes procesador,
        IAlmacenamientoArchivos almacenamiento,
        ICurrentUserService currentUser,
        IVerificadorBloqueo bloqueos,
        TimeProvider timeProvider)
    {
        _bloqueos = bloqueos;
        _conversaciones = conversaciones;
        _registrador = registrador;
        _procesador = procesador;
        _almacenamiento = almacenamiento;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<MensajeDto> EjecutarAsync(
        Guid conversacionId,
        Stream contenido,
        string nombreArchivo,
        string contentType,
        long tamanoBytes,
        CancellationToken cancellationToken = default)
    {
        var autorId = _currentUser.ObtenerUsuarioIdObligatorio();
        var conversacion = await ObtenedorConversacionParticipante.ObtenerAsync(
            _conversaciones, conversacionId, autorId, cancellationToken);

        // HU-07.3: con un bloqueo no se sube nada.
        await _bloqueos.ValidarSinBloqueoAsync(autorId, conversacion.OtroParticipante(autorId), cancellationToken);

        var error = ValidadorArchivoImagen.Validar(contenido, nombreArchivo, contentType, tamanoBytes);
        if (error is not null)
            throw new DomainException(error);

        await using var imagen = await _procesador.ProcesarAsync(contenido, UsoImagen.Publicacion, cancellationToken);
        var url = await _almacenamiento.SubirArchivoAsync(
            imagen.Contenido,
            Path.ChangeExtension(nombreArchivo, imagen.Extension),
            imagen.ContentType,
            $"{CarpetaChat}/{conversacion.Id}",
            cancellationToken);

        try
        {
            var mensaje = Mensaje.CrearFoto(conversacion.Id, autorId, url, _timeProvider.GetUtcNow());
            return await _registrador.RegistrarAsync(conversacion, mensaje, cancellationToken);
        }
        catch
        {
            await _almacenamiento.EliminarArchivoAsync(url, CancellationToken.None);
            throw;
        }
    }
}
