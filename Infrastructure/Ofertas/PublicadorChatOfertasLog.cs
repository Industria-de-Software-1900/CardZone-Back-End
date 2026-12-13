using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Ofertas;

/// <summary>
/// HU-07.2: implementación provisional mientras el chat (HU-07.1, ChatHub) no está en main: solo registra el
/// mensaje. Al integrarlo, se reemplaza por una que guarde el mensaje y lo emita por el hub.
/// </summary>
public class PublicadorChatOfertasLog : IPublicadorChatOfertas
{
    private readonly ILogger<PublicadorChatOfertasLog> _logger;

    public PublicadorChatOfertasLog(ILogger<PublicadorChatOfertasLog> logger)
    {
        _logger = logger;
    }

    public Task PublicarAsync(MensajeOfertaChat mensaje, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Chat {ConversacionId}: {Texto} (oferta {OfertaId}, autor {AutorId}).",
            mensaje.ConversacionId, mensaje.Texto, mensaje.OfertaId, mensaje.AutorId);
        return Task.CompletedTask;
    }
}
