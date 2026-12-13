using Application.Features.Ofertas.DTOs;

namespace Application.Features.Ofertas.Interfaces;

/// <summary>
/// HU-07.2: publica en el chat (HU-07.1, ChatHub) el mensaje de sistema de cada cambio de oferta. Mientras el
/// chat no esté en main, la implementación solo lo registra en el log.
/// </summary>
public interface IPublicadorChatOfertas
{
    Task PublicarAsync(MensajeOfertaChat mensaje, CancellationToken cancellationToken = default);
}
