using Application.Features.Publicaciones.DTOs;

namespace Application.Features.Publicaciones.Interfaces;

public interface IDetallePublicacionRepository
{
    /// <summary>Detalle completo; null si no existe o fue eliminada.</summary>
    Task<DetallePublicacionDto?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Datos mínimos para similares; null si no existe o fue eliminada.</summary>
    Task<CriterioSimilaresDto?> ObtenerCriterioSimilaresAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Activas, no eliminadas, del mismo juego o plataforma, sin incluir la publicación de origen.</summary>
    Task<IReadOnlyList<PublicacionSimilarDto>> ListarSimilaresAsync(
        CriterioSimilaresDto criterio, int maximo, CancellationToken cancellationToken = default);

    /// <summary>Suma una vista de forma atómica (UPDATE vistas = vistas + 1).</summary>
    Task RegistrarVistaAsync(Guid id, CancellationToken cancellationToken = default);
}
