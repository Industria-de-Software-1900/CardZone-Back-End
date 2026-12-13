namespace Application.Features.Notificaciones.Interfaces;

/// <summary>
/// Punto único para avisar a un usuario. Respeta sus preferencias por canal: la notificación dentro de la app
/// (canal App) y el push al teléfono (canal Push).
/// </summary>
public interface INotificacionService
{
    Task NotificarAsync(
        Guid usuarioId,
        string tipo,
        string titulo,
        string texto,
        string? enlace,
        CancellationToken cancellationToken = default);
}
