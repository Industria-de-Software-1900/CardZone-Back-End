using System;
using Application.Features.Cards.Validators;
using Application.Features.Cuentas.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using CardZone.Application.Features.Catalogos.Interfaces;
using CardZone.Application.Features.Cuentas.Services;
using CardZone.Application.Features.Catalogos.Services;
using Application.Features.Cuentas.Services;


namespace CardZone.Application;


public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegistroRequestValidator>();
        services.AddScoped<IRegistrarUsuario, RegistrarUsuario>();
        services.AddSingleton<ICatalogoCiudadesService, CatalogoCiudadesService>();
        services.AddScoped<IIniciarSesion, IniciarSesion>();
        services.AddScoped<IRefrescarToken, RefrescarToken>();
        services.AddScoped<ICerrarSesion, CerrarSesion>();
        services.AddScoped<ISolicitarRecuperacionContrasena, SolicitarRecuperacionContrasena>();
        services.AddScoped<IRestablecerContrasena, RestablecerContrasena>();
        return services;
    }
}
