using Application.Features.Bloqueos.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Core.Entities;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Mensajes.Services;

/// <summary>
/// HU-07.1: mensaje de texto enviado por el hub /hubs/chat. HU-07.3: no se envía si hay un bloqueo entre los dos;
/// si contiene palabras de riesgo se entrega igual, marcado.
/// </summary>
public class EnviarMensajeTexto : IEnviarMensajeTexto
{
    private readonly IConversacionRepository _conversaciones;
    private readonly IRegistradorMensajes _registrador;
    private readonly IValidator<EnviarMensajeTextoRequest> _validator;
    private readonly IVerificadorBloqueo _bloqueos;
    private readonly IPalabrasRiesgoProvider _palabrasRiesgo;
    private readonly TimeProvider _timeProvider;

    public EnviarMensajeTexto(
        IConversacionRepository conversaciones,
        IRegistradorMensajes registrador,
        IValidator<EnviarMensajeTextoRequest> validator,
        IVerificadorBloqueo bloqueos,
        IPalabrasRiesgoProvider palabrasRiesgo,
        TimeProvider timeProvider)
    {
        _bloqueos = bloqueos;
        _palabrasRiesgo = palabrasRiesgo;
        _conversaciones = conversaciones;
        _registrador = registrador;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<MensajeDto> EjecutarAsync(
        Guid autorId,
        Guid conversacionId,
        EnviarMensajeTextoRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var conversacion = await ObtenedorConversacionParticipante.ObtenerAsync(
            _conversaciones, conversacionId, autorId, cancellationToken);

        await _bloqueos.ValidarSinBloqueoAsync(autorId, conversacion.OtroParticipante(autorId), cancellationToken);

        var mensaje = Mensaje.CrearTexto(conversacion.Id, autorId, request.Texto ?? string.Empty, _timeProvider.GetUtcNow());
        if (DetectorRiesgo.ContieneRiesgo(mensaje.Texto, await _palabrasRiesgo.ObtenerActivasAsync(cancellationToken)))
            mensaje.MarcarRiesgo();

        return await _registrador.RegistrarAsync(conversacion, mensaje, cancellationToken);
    }
}
