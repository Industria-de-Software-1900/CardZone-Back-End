using Application.Common.Interfaces;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Notifications;

/// <summary>
/// IServicioPush con Firebase Cloud Messaging (HU-14.2). Es singleton: crea una sola vez la FirebaseApp.
/// Los fallos de Firebase se registran y no se propagan; los tokens rechazados como inválidos se devuelven
/// para que NotificacionService los borre.
/// </summary>
public class FirebaseServicioPush : IServicioPush
{
    private const string NombreApp = "cardzone";
    private const int MaximoTokensPorLote = 500; // límite de FCM por multicast

    private readonly FirebaseMessaging _messaging;
    private readonly ILogger<FirebaseServicioPush> _logger;

    public FirebaseServicioPush(IOptions<PushOptions> options, ILogger<FirebaseServicioPush> logger)
    {
        _logger = logger;

        var opciones = options.Value;
        var app = FirebaseApp.GetInstance(NombreApp) ?? FirebaseApp.Create(
            new AppOptions
            {
                Credential = CrearCredencial(opciones),
                ProjectId = string.IsNullOrWhiteSpace(opciones.ProyectoId) ? null : opciones.ProyectoId
            },
            NombreApp);

        _messaging = FirebaseMessaging.GetMessaging(app);
    }

    public async Task<ResultadoPush> EnviarAsync(
        MensajePush mensaje,
        IReadOnlyCollection<string> tokens,
        CancellationToken cancellationToken = default)
    {
        if (tokens.Count == 0)
            return ResultadoPush.Vacio;

        var enviados = 0;
        var invalidos = new List<string>();

        foreach (var lote in tokens.Chunk(MaximoTokensPorLote))
        {
            try
            {
                var respuesta = await _messaging.SendEachForMulticastAsync(Construir(mensaje, lote), cancellationToken);

                for (var i = 0; i < respuesta.Responses.Count; i++)
                {
                    var resultado = respuesta.Responses[i];
                    if (resultado.IsSuccess)
                    {
                        enviados++;
                    }
                    else if (EsTokenInvalido(resultado.Exception?.MessagingErrorCode))
                    {
                        invalidos.Add(lote[i]);
                    }
                    else
                    {
                        _logger.LogWarning(resultado.Exception,
                            "Firebase no pudo entregar un push ({Codigo}); el token se conserva.",
                            resultado.Exception?.MessagingErrorCode);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló el envío de push a Firebase ({Cantidad} dispositivos).", lote.Length);
            }
        }

        return new ResultadoPush(enviados, invalidos);
    }

    /// <summary>
    /// Códigos con los que Firebase indica que el token no sirve: Unregistered (app desinstalada o token
    /// vencido) e InvalidArgument (token mal formado; el contenido del mensaje lo controlamos nosotros).
    /// El resto (cuota, servicio no disponible, error interno) son fallos pasajeros: el token se conserva.
    /// </summary>
    public static bool EsTokenInvalido(MessagingErrorCode? codigo) =>
        codigo is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument;

    private static MulticastMessage Construir(MensajePush mensaje, string[] tokens) => new()
    {
        Tokens = tokens,
        Notification = new Notification { Title = mensaje.Titulo, Body = mensaje.Texto },
        Data = mensaje.Datos,
        Android = new AndroidConfig { Priority = Priority.High },
        Apns = new ApnsConfig { Aps = new Aps { Sound = "default" } }
    };

    private static GoogleCredential CrearCredencial(PushOptions opciones)
    {
        if (!string.IsNullOrWhiteSpace(opciones.CredencialesJson))
            return GoogleCredential.FromJson(opciones.CredencialesJson);

        if (!string.IsNullOrWhiteSpace(opciones.CredencialesRuta))
            return GoogleCredential.FromFile(opciones.CredencialesRuta);

        throw new InvalidOperationException(
            "Push:Proveedor es Firebase pero faltan las credenciales (Push__CredencialesJson o GOOGLE_APPLICATION_CREDENTIALS).");
    }
}
