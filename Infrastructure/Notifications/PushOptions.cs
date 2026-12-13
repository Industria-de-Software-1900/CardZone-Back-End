namespace Infrastructure.Notifications;

/// <summary>
/// Sección Push. Las credenciales de Firebase NO van en appsettings.json: se pasan por variables de entorno
/// (Push__CredencialesJson con el JSON de la cuenta de servicio, o GOOGLE_APPLICATION_CREDENTIALS con la ruta al archivo)
/// o por user-secrets en desarrollo.
/// </summary>
public class PushOptions
{
    public const string SectionName = "Push";

    public const string ProveedorSimulador = "Simulador";
    public const string ProveedorFirebase = "Firebase";

    /// <summary>"Simulador" (por defecto: solo registra el envío en el log) o "Firebase".</summary>
    public string Proveedor { get; set; } = ProveedorSimulador;

    /// <summary>Contenido del JSON de la cuenta de servicio de Firebase (secreto).</summary>
    public string? CredencialesJson { get; set; }

    /// <summary>Ruta al archivo JSON de la cuenta de servicio. Si falta, se usa GOOGLE_APPLICATION_CREDENTIALS.</summary>
    public string? CredencialesRuta { get; set; }

    /// <summary>Id del proyecto de Firebase; opcional, normalmente va dentro de las credenciales.</summary>
    public string? ProyectoId { get; set; }
}
