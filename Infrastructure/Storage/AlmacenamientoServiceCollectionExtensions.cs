using Amazon.Runtime;
using Amazon.S3;
using Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure.Storage;

public static class AlmacenamientoServiceCollectionExtensions
{
    /// <summary>
    /// Registra IAlmacenamientoArchivos según Almacenamiento:Proveedor: R2 (por defecto) o Local.
    /// Con R2 valida las credenciales al arrancar.
    /// </summary>
    public static IServiceCollection AddAlmacenamientoArchivos(this IServiceCollection services, IConfiguration configuration)
    {
        var seccion = configuration.GetSection(AlmacenamientoOptions.SectionName);
        services.Configure<AlmacenamientoOptions>(seccion);

        var proveedor = seccion[nameof(AlmacenamientoOptions.Proveedor)] ?? AlmacenamientoOptions.ProveedorR2;

        if (string.Equals(proveedor, AlmacenamientoOptions.ProveedorLocal, StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IAlmacenamientoArchivos, AlmacenamientoArchivosLocal>();
            return services;
        }

        if (!string.Equals(proveedor, AlmacenamientoOptions.ProveedorR2, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Almacenamiento:Proveedor '{proveedor}' no es válido. Usa '{AlmacenamientoOptions.ProveedorR2}' o '{AlmacenamientoOptions.ProveedorLocal}'.");
        }

        services.AddOptions<R2Options>()
            .Bind(configuration.GetSection(R2Options.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.AccessKeyId) && !string.IsNullOrWhiteSpace(o.SecretAccessKey),
                "R2:AccessKeyId y R2:SecretAccessKey son obligatorios (user-secrets o variables de entorno).")
            .Validate(o => !string.IsNullOrWhiteSpace(o.AccountId) && !o.AccountId.Contains('/') && !o.AccountId.Contains('.'),
                "R2:AccountId debe ser solo el ID de la cuenta, sin https:// ni dominio.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Bucket), "R2:Bucket es obligatorio.")
            .Validate(o => Uri.TryCreate(o.PublicBaseUrl, UriKind.Absolute, out var uri)
                           && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp),
                "R2:PublicBaseUrl debe ser la URL pública del bucket (dominio propio o https://pub-xxxx.r2.dev).")
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var r2 = sp.GetRequiredService<IOptions<R2Options>>().Value;
            var config = new AmazonS3Config
            {
                ServiceURL = r2.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = "auto",
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            };
            return new AmazonS3Client(new BasicAWSCredentials(r2.AccessKeyId, r2.SecretAccessKey), config);
        });

        services.AddScoped<IAlmacenamientoArchivos, R2AlmacenamientoArchivos>();
        return services;
    }
}
