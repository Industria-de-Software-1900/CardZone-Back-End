namespace Application.Features.Mensajes.DTOs;

public record PublicacionConversacionDto(Guid Id, string Titulo, string? FotoUrl, decimal? Precio);

public record InterlocutorDto(Guid Id, string NombreUsuario);

public record UltimoMensajeDto(string? Texto, bool TieneFoto, DateTimeOffset EnviadoEn);

/// <summary>
/// Conversación vista por uno de sus participantes (el interlocutor es el otro).
/// HU-07.3: BloqueadoPorMi / BloqueadoPorOtro indican si alguno bloqueó al otro (no se puede escribir).
/// </summary>
public record ConversacionDto(
    Guid Id,
    PublicacionConversacionDto Publicacion,
    InterlocutorDto Interlocutor,
    UltimoMensajeDto? UltimoMensaje,
    int NoLeidos,
    bool BloqueadoPorMi,
    bool BloqueadoPorOtro);

/// <summary>
/// OfertaId: en vivo lo trae el mensaje de sistema de una oferta (HU-07.2); en el historial es null (mensaje no guarda oferta_id).
/// MarcadoRiesgo (HU-07.3): el texto tiene palabras de riesgo; el front muestra un aviso.
/// </summary>
public record MensajeDto(
    Guid Id,
    Guid ConversacionId,
    Guid AutorId,
    string? Texto,
    string? FotoUrl,
    Guid? OfertaId,
    DateTimeOffset EnviadoEn,
    bool MarcadoRiesgo);

public record AbrirConversacionRequest(Guid PublicacionId);

public record AbrirConversacionResponse(Guid Id);

/// <summary>Creada = false si se reutilizó la conversación que ya existía.</summary>
public record AbrirConversacionResultado(Guid Id, bool Creada);

public class ListarMensajesQuery
{
    public int Limite { get; init; } = 100;
}

/// <summary>Texto que llega por el hub (EnviarMensaje).</summary>
public record EnviarMensajeTextoRequest(string? Texto);
