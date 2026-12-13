using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Core.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Infrastructure.Notifications.TiempoReal;

/// <summary>
/// HU-07.1: chat en vivo. El cliente se conecta a /hubs/chat con ?access_token=..., invoca
/// <c>EnviarMensaje(conversacionId, texto)</c> (devuelve el MensajeDto) y escucha <see cref="EventoMensaje"/>,
/// que llega a los dos participantes en todas sus conexiones. Solo delega en el caso de uso.
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    public const string Ruta = "/hubs/chat";
    public const string EventoMensaje = "MensajeRecibido";

    private readonly IEnviarMensajeTexto _enviarMensaje;

    public ChatHub(IEnviarMensajeTexto enviarMensaje)
    {
        _enviarMensaje = enviarMensaje;
    }

    public async Task<MensajeDto> EnviarMensaje(Guid conversacionId, string? texto)
    {
        if (!Guid.TryParse(Context.UserIdentifier, out var autorId))
            throw new HubException("No se pudo identificar al usuario autenticado.");

        try
        {
            return await _enviarMensaje.EjecutarAsync(
                autorId, conversacionId, new EnviarMensajeTextoRequest(texto), Context.ConnectionAborted);
        }
        catch (ValidationException ex)
        {
            throw new HubException(ex.Errors.FirstOrDefault()?.ErrorMessage ?? "El mensaje no es válido.");
        }
        catch (Exception ex) when (ex is DomainException or NotFoundException or ReglaNegocioException)
        {
            // HubException es la única cuyo mensaje llega al cliente; el resto se oculta.
            throw new HubException(ex.Message);
        }
    }
}
