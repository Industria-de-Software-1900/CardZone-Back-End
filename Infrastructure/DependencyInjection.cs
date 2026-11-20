using Application.Common.Interfaces;
using CardZone.Infrastructure.Identity;
using CardZone.Infrastructure.Persistence;
using CardZone.Infrastructure.Services;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Infrastructure.Persistence.Repositories;


namespace CardZone.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
                   .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.Configure<JwtOptions>(opts =>
            {
                opts.SecretKey = configuration["Jwt:SecretKey"] ?? string.Empty;
                opts.Issuer = configuration["Jwt:Issuer"] ?? "CardZone.Api";
                opts.Audience = configuration["Jwt:Audience"] ?? "CardZone.Clients";
                opts.AccessTokenMinutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var min) ? min : 15;
                opts.RefreshTokenDays = int.TryParse(configuration["Jwt:RefreshTokenDays"], out var days) ? days : 7;
            });


        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;

                        // Regla HU-01.2: bloqueo de 15 minutos tras 5 intentos fallidos
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IVerificationService, EmailVerificationService>();
        services.AddScoped<IJwtGenerator, GeneradorJwt>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();


        

        return services;
    }

    
}