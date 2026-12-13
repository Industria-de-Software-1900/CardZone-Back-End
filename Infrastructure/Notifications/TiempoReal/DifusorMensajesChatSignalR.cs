using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Infrastructure.Notifications.TiempoReal;

/// <summary>Emite MensajeRecibido a todas las conexiones abiertas de los participantes.</summary>
public class DifusorMensajesChatSignalR : IDifusorMensajesChat
{
    private readonly IHubContext<ChatHub> _hub;

    public DifusorMensajesChatSignalR(IHubContext<ChatHub> hub)
    {
        _hub = hub;
    }

    public Task DifundirAsync(IReadOnlyList<Guid> usuarios, MensajeDto mensaje, CancellationToken cancellationToken = default) =>
        _hub.Clients
            .Users(usuarios.Distinct().Select(u => u.ToString()).ToList())
            .SendAsync(ChatHub.EventoMensaje, mensaje, cancellationToken);
}
