using Core.Entities;

namespace Application.Features.Notificaciones.Interfaces;

public interface INotificacionWriteRepository
{
    /// <summary>Se persiste con IUnitOfWork.SaveChangesAsync.</summary>
    void Agregar(Notificacion notificacion);
}
