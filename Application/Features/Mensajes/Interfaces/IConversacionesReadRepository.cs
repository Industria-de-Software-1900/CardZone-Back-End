using Application.Features.Mensajes.DTOs;

namespace Application.Features.Mensajes.Interfaces;

public interface IConversacionesReadRepository
{
    /// <summary>Conversaciones del usuario, la de actividad más reciente primero.</summary>
    Task<IReadOnlyList<ConversacionDto>> ListarAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>null si no existe o el usuario no participa.</summary>
    Task<ConversacionDto?> ObtenerAsync(Guid conversacionId, Guid usuarioId, CancellationToken cancellationToken = default);

    Task<bool> EsParticipanteAsync(Guid conversacionId, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Los últimos <paramref name="limite"/> mensajes, del más antiguo al más nuevo.</summary>
    Task<IReadOnlyList<MensajeDto>> ListarMensajesAsync(
        Guid conversacionId, int limite, CancellationToken cancellationToken = default);
}
