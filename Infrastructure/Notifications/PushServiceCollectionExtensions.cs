using Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Notifications;

public static class PushServiceCollectionExtensions
{
    /// <summary>
    /// Registra IServicioPush según Push:Proveedor: Simulador (por defecto) o Firebase.
    /// Con Firebase valida al arrancar que haya credenciales, tomadas de variables de entorno.
    /// </summary>
    public static IServiceCollection AddServicioPush(this IServiceCollection services, IConfiguration configuration)
    {
        var seccion = configuration.GetSection(PushOptions.SectionName);
        var proveedor = seccion[nameof(PushOptions.Proveedor)] ?? PushOptions.ProveedorSimulador;

        if (string.Equals(proveedor, PushOptions.ProveedorSimulador, StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IServicioPush, SimuladorServicioPush>();
            return services;
        }

        if (!string.Equals(proveedor, PushOptions.ProveedorFirebase, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Push:Proveedor '{proveedor}' no es válido. Usa '{PushOptions.ProveedorFirebase}' o '{PushOptions.ProveedorSimulador}'.");
        }

        services.AddOptions<PushOptions>()
            .Bind(seccion)
            .PostConfigure(o => o.CredencialesRuta ??= Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS"))
            .Validate(o => !string.IsNullOrWhiteSpace(o.CredencialesJson) || !string.IsNullOrWhiteSpace(o.CredencialesRuta),
                "Push: faltan las credenciales de Firebase. Define Push__CredencialesJson o GOOGLE_APPLICATION_CREDENTIALS " +
                "(variables de entorno o user-secrets).")
            .ValidateOnStart();

        services.AddSingleton<IServicioPush, FirebaseServicioPush>();
        return services;
    }
}
