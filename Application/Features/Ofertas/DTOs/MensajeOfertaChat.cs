namespace Application.Features.Ofertas.DTOs;

/// <summary>Mensaje de sistema de un cambio de oferta para el chat (el front lo recibe con ofertaId).</summary>
public record MensajeOfertaChat(Guid ConversacionId, Guid AutorId, Guid OfertaId, string Texto, DateTimeOffset EnviadoEn);
