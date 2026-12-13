using Application.Common.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;

namespace Application.Features.Notificaciones.Services;

/// <summary>
/// HU-14.2: guarda la notificación (canal App) y manda el push (canal Push) a los teléfonos del usuario.
/// El enlace interno viaja en los datos del push para que la app abra la pantalla correcta al tocarlo.
/// </summary>
public class NotificacionService : INotificacionService
{
    public const string ClaveTipo = "tipo";
    public const string ClaveEnlace = "enlace";
    public const string ClaveNotificacionId = "notificacionId";

    private readonly IPreferenciaNotificacionRepository _preferencias;
    private readonly INotificacionWriteRepository _notificaciones;
    private readonly IDispositivoRepository _dispositivos;
    private readonly IServicioPush _push;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public NotificacionService(
        IPreferenciaNotificacionRepository preferencias,
        INotificacionWriteRepository notificaciones,
        IDispositivoRepository dispositivos,
        IServicioPush push,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _preferencias = preferencias;
        _notificaciones = notificaciones;
        _dispositivos = dispositivos;
        _push = push;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task NotificarAsync(
        Guid usuarioId,
        string tipo,
        string titulo,
        string texto,
        string? enlace,
        CancellationToken cancellationToken = default)
    {
        Notificacion? notificacion = null;

        if (await _preferencias.EstaActivoAsync(usuarioId, tipo, CanalesNotificacion.App, cancellationToken))
        {
            notificacion = Notificacion.Crear(usuarioId, tipo, titulo, texto, enlace, _timeProvider.GetUtcNow());
            _notificaciones.Agregar(notificacion);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // El push sale después de guardar: si Firebase tarda o falla, la notificación en la app ya existe.
        if (await _preferencias.EstaActivoAsync(usuarioId, tipo, CanalesNotificacion.Push, cancellationToken))
            await EnviarPushAsync(usuarioId, tipo, titulo, texto, enlace, notificacion, cancellationToken);
    }

    private async Task EnviarPushAsync(
        Guid usuarioId,
        string tipo,
        string titulo,
        string texto,
        string? enlace,
        Notificacion? notificacion,
        CancellationToken cancellationToken)
    {
        var tokens = await _dispositivos.ListarTokensAsync(usuarioId, cancellationToken);
        if (tokens.Count == 0)
            return;

        var datos = new Dictionary<string, string> { [ClaveTipo] = tipo };
        if (!string.IsNullOrWhiteSpace(enlace))
            datos[ClaveEnlace] = enlace;
        if (notificacion is not null)
            datos[ClaveNotificacionId] = notificacion.Id.ToString();

        var resultado = await _push.EnviarAsync(new MensajePush(titulo, texto, datos), tokens, cancellationToken);

        // Firebase dice que estos tokens ya no sirven (app desinstalada, token vencido): se borran.
        if (resultado.TokensInvalidos.Count > 0)
            await _dispositivos.EliminarTokensAsync(resultado.TokensInvalidos, cancellationToken);
    }
}
