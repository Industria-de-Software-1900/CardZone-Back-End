using Core.Entities;

namespace Application.Features.Alertas.Interfaces;

public interface IAlertaBusquedaRepository
{
    Task<int> ContarActivasAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Alertas del usuario (sin seguimiento), de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<AlertaBusqueda>> ListarAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Alerta con seguimiento; null si no existe o es de otro usuario.</summary>
    Task<AlertaBusqueda?> ObtenerPropiaAsync(Guid alertaId, Guid usuarioId, CancellationToken cancellationToken = default);

    void Agregar(AlertaBusqueda alerta);

    void Eliminar(AlertaBusqueda alerta);
}
