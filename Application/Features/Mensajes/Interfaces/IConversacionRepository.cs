using Core.Entities;

namespace Application.Features.Mensajes.Interfaces;

public interface IConversacionRepository
{
    /// <summary>Con seguimiento; null si no existe.</summary>
    Task<Conversacion?> ObtenerAsync(Guid conversacionId, CancellationToken cancellationToken = default);

    Task<Conversacion?> ObtenerPorPublicacionYCompradorAsync(
        Guid publicacionId, Guid compradorId, CancellationToken cancellationToken = default);

    void Agregar(Conversacion conversacion);
}
