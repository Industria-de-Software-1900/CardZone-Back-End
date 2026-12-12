namespace Application.Features.Resenas.Interfaces;

/// <summary>
/// Mantiene el resumen de calificaciones del usuario (promedio y ventas completadas). Se implementa en
/// Infrastructure porque esos campos viven en la tabla de usuarios (Identity).
/// </summary>
public interface IResumenCalificacionesService
{
    /// <summary>
    /// Recalcula desde las reseñas guardadas el promedio del rol indicado y, si es Vendedor, las ventas completadas.
    /// Debe llamarse dentro de la misma transacción, después de guardar la reseña.
    /// </summary>
    Task RecalcularAsync(Guid usuarioId, string rol, CancellationToken cancellationToken = default);
}
