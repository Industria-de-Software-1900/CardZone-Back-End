using System;
using Application.Features.Cards.Validators;
using Application.Features.Cuentas.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using CardZone.Application.Features.Catalogos.Interfaces;
using CardZone.Application.Features.Cuentas.Services;
using CardZone.Application.Features.Catalogos.Services;


namespace CardZone.Application;


public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegistroRequestValidator>();
        services.AddScoped<IRegistrarUsuario, RegistrarUsuario>();
        services.AddSingleton<ICatalogoCiudadesService, CatalogoCiudadesService>();
        return services;
    }
}
