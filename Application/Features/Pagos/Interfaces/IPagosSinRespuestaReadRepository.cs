using Application.Features.Pagos.DTOs;

namespace Application.Features.Pagos.Interfaces;

public interface IPagosSinRespuestaReadRepository
{
    /// <summary>
    /// Comprobantes en revisión subidos en o antes de <paramref name="subidosHasta"/> que todavía
    /// no tienen una notificación PagoSinRespuesta posterior a su subida.
    /// </summary>
    Task<IReadOnlyList<PagoSinRespuesta>> ListarAsync(
        DateTimeOffset subidosHasta,
        CancellationToken cancellationToken = default);

    /// <summary>Ids de los usuarios con rol Administrador o Super_Administrador (moderación).</summary>
    Task<IReadOnlyList<Guid>> ListarModeradoresAsync(CancellationToken cancellationToken = default);
}
