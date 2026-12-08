using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Caching;

public static class DecoratorServiceCollectionExtensions
{
    /// <summary>
    /// Envuelve el registro existente de <typeparamref name="TService"/> con <typeparamref name="TDecorator"/>,
    /// conservando su ciclo de vida.
    /// </summary>
    public static IServiceCollection Decorar<TService, TDecorator>(this IServiceCollection services)
        where TService : class
        where TDecorator : class, TService
    {
        var original = services.LastOrDefault(d => d.ServiceType == typeof(TService))
            ?? throw new InvalidOperationException(
                $"No hay un registro de {typeof(TService).Name} para decorar. Registra el servicio antes del decorator.");

        services.Remove(original);
        services.Add(new ServiceDescriptor(
            typeof(TService),
            sp => ActivatorUtilities.CreateInstance<TDecorator>(sp, CrearOriginal(sp, original)),
            original.Lifetime));

        return services;
    }

    private static object CrearOriginal(IServiceProvider sp, ServiceDescriptor original)
    {
        if (original.ImplementationInstance is not null)
            return original.ImplementationInstance;

        if (original.ImplementationFactory is not null)
            return original.ImplementationFactory(sp);

        var tipo = original.ImplementationType
            ?? throw new InvalidOperationException($"El registro de {original.ServiceType.Name} no tiene implementación.");

        return ActivatorUtilities.CreateInstance(sp, tipo);
    }
}
