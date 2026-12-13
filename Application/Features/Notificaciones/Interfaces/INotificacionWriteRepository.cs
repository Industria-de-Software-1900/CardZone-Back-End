using Core.Entities;

namespace Application.Features.Notificaciones.Interfaces;

public interface INotificacionWriteRepository
{
    /// <summary>Se persiste con IUnitOfWork.SaveChangesAsync.</summary>
    void Agregar(Notificacion notificacion);

    /// <summary>Notificación del usuario con seguimiento; null si no existe o es de otro usuario.</summary>
    Task<Notificacion?> ObtenerDelUsuarioAsync(Guid id, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Marca como leídas todas las no leídas del usuario (actualización directa). Devuelve cuántas.</summary>
    Task<int> MarcarTodasLeidasAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken cancellationToken = default);
}
