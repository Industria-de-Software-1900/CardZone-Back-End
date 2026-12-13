namespace Core.Events;

/// <summary>HU-07.1: se envió un mensaje de chat; Texto es null si fue una foto.</summary>
public record MensajeEnviado(
    Guid ConversacionId,
    Guid MensajeId,
    Guid AutorId,
    Guid DestinatarioId,
    string? Texto,
    DateTimeOffset OcurridoEn) : IEventoDominio;
