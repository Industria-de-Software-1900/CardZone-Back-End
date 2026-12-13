using Core.Entities;

namespace Application.Features.Verificaciones.Interfaces;

public interface ISolicitudVerificacionRepository
{
    /// <summary>true si la publicación ya tiene una solicitud Pendiente o EnRevision.</summary>
    Task<bool> ExisteAbiertaAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    /// <summary>La solicitud con seguimiento; null si no existe.</summary>
    Task<SolicitudVerificacion?> ObtenerAsync(Guid solicitudId, CancellationToken cancellationToken = default);

    void Agregar(SolicitudVerificacion solicitud);
}
