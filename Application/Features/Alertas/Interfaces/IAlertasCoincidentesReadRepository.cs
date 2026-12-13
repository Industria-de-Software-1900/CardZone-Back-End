namespace Application.Features.Alertas.Interfaces;

public interface IAlertasCoincidentesReadRepository
{
    /// <summary>
    /// Usuarios (sin repetir) con alguna alerta activa que coincide con la publicación: texto, categoría,
    /// condición, ciudad y precio máximo. Excluye al vendedor de la publicación.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListarUsuariosAsync(Guid publicacionId, CancellationToken cancellationToken = default);
}
