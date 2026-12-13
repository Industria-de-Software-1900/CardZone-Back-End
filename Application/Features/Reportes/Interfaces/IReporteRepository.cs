using Core.Entities;

namespace Application.Features.Reportes.Interfaces;

public interface IReporteRepository
{
    /// <summary>Vendedor de la publicación; null si no existe o está eliminada.</summary>
    Task<Guid?> ObtenerVendedorPublicacionVigenteAsync(Guid publicacionId, CancellationToken cancellationToken = default);

    Task<bool> UsuarioExisteAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>true si el autor ya tiene un reporte Pendiente contra ese objetivo.</summary>
    Task<bool> ExisteAbiertoAsync(
        Guid autorId, string tipoObjetivo, Guid objetivoId, CancellationToken cancellationToken = default);

    void Agregar(Reporte reporte);
}
