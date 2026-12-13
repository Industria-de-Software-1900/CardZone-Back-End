using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Mensajes.Services;

/// <summary>HU-07.1: mensaje de texto enviado por el hub /hubs/chat.</summary>
public class EnviarMensajeTexto : IEnviarMensajeTexto
{
    private readonly IConversacionRepository _conversaciones;
    private readonly IRegistradorMensajes _registrador;
    private readonly IValidator<EnviarMensajeTextoRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public EnviarMensajeTexto(
        IConversacionRepository conversaciones,
        IRegistradorMensajes registrador,
        IValidator<EnviarMensajeTextoRequest> validator,
        TimeProvider timeProvider)
    {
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

        var mensaje = Mensaje.CrearTexto(conversacion.Id, autorId, request.Texto ?? string.Empty, _timeProvider.GetUtcNow());
        return await _registrador.RegistrarAsync(conversacion, mensaje, cancellationToken);
    }
}
