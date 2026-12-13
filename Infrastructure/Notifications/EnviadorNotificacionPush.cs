using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;

namespace Infrastructure.Notifications;

/// <summary>
/// Canal Push (HU-14.2): manda la notificación ya guardada a los teléfonos del usuario. El enlace interno viaja
/// en los datos del push para que la app abra la pantalla correcta al tocarlo.
/// </summary>
public class EnviadorNotificacionPush : IEnviadorNotificacion
{
    public const string ClaveTipo = "tipo";
    public const string ClaveEnlace = "enlace";
    public const string ClaveNotificacionId = "notificacionId";

    private readonly IDispositivoRepository _dispositivos;
    private readonly IServicioPush _push;

    public EnviadorNotificacionPush(IDispositivoRepository dispositivos, IServicioPush push)
    {
        _dispositivos = dispositivos;
        _push = push;
    }

    public string Canal => CanalesNotificacion.Push;

    public async Task EnviarAsync(
        Notificacion notificacion,
        DestinatarioNotificacion destinatario,
        CancellationToken cancellationToken = default)
    {
        var tokens = await _dispositivos.ListarTokensAsync(notificacion.UsuarioId, cancellationToken);
        if (tokens.Count == 0)
            return;

        var datos = new Dictionary<string, string>
        {
            [ClaveTipo] = notificacion.Tipo,
            [ClaveNotificacionId] = notificacion.Id.ToString()
        };
        if (!string.IsNullOrWhiteSpace(notificacion.Enlace))
            datos[ClaveEnlace] = notificacion.Enlace;

        var resultado = await _push.EnviarAsync(
            new MensajePush(notificacion.Titulo, notificacion.Texto, datos), tokens, cancellationToken);

        // Firebase dice que estos tokens ya no sirven (app desinstalada, token vencido): se borran.
        if (resultado.TokensInvalidos.Count > 0)
            await _dispositivos.EliminarTokensAsync(resultado.TokensInvalidos, cancellationToken);
    }
}
