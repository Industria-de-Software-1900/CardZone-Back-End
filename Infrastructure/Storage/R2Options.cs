namespace Infrastructure.Storage;

/// <summary>
/// Credenciales y destino de Cloudflare R2 (sección "R2"). Solo desde user-secrets o variables de entorno
/// (R2__AccountId, ...); nunca en appsettings ni en código.
/// </summary>
public class R2Options
{
    public const string SectionName = "R2";

    /// <summary>Solo el ID de la cuenta, sin URL: el endpoint se arma como https://{AccountId}.r2.cloudflarestorage.com.</summary>
    public string AccountId { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;

    /// <summary>URL pública del bucket (dominio propio o https://pub-xxxx.r2.dev), base de las URLs devueltas.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    public string ServiceUrl => $"https://{AccountId}.r2.cloudflarestorage.com";
}
