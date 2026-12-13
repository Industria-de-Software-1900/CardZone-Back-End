namespace Application.Features.Mensajes.DTOs;

public record PublicacionConversacionDto(Guid Id, string Titulo, string? FotoUrl, decimal? Precio);

public record InterlocutorDto(Guid Id, string NombreUsuario);

public record UltimoMensajeDto(string? Texto, bool TieneFoto, DateTimeOffset EnviadoEn);

/// <summary>Conversación vista por uno de sus participantes (el interlocutor es el otro).</summary>
public record ConversacionDto(
    Guid Id,
    PublicacionConversacionDto Publicacion,
    InterlocutorDto Interlocutor,
    UltimoMensajeDto? UltimoMensaje,
    int NoLeidos);

/// <summary>OfertaId queda para HU-07.2 (mensajes de sistema de ofertas); por ahora siempre null.</summary>
public record MensajeDto(
    Guid Id,
    Guid ConversacionId,
    Guid AutorId,
    string? Texto,
    string? FotoUrl,
    Guid? OfertaId,
    DateTimeOffset EnviadoEn);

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
