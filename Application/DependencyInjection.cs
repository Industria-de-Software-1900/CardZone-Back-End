using System;
using Application.Features.Cards.Validators;
using Application.Features.Cuentas.Interfaces;
using Application.Features.Cuentas.Services;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;


namespace CardZone.Application;


public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegistroRequestValidator>();
        services.AddScoped<IRegistrarUsuario, RegistrarUsuario>();

        return services;
    }
}
