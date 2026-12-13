using Application.Features.Administracion.Interfaces;
using Application.Features.Pedidos.Interfaces;
using Infrastructure.Auditoria;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Features.Alertas.Interfaces;
using Application.Features.Busqueda.Interfaces;
using Application.Features.Deseos.Interfaces;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Explorar.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Pagos.Interfaces;
using Infrastructure.Pagos;
using Infrastructure.Pedidos;
using Infrastructure.Ofertas;
using Application.Features.Ofertas.Interfaces;
using Infrastructure.Eventos;
using Infrastructure.Notifications.TiempoReal;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Usuarios.Interfaces;
using Application.Features.Verificacion.Interfaces;
using Application.Features.Verificaciones.Interfaces;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Reportes.Interfaces;
using Application.Features.Vendedor.Interfaces;
using Application.Features.Resenas.Interfaces;
using CardZone.Infrastructure.Identity;
using CardZone.Infrastructure.Persistence;
using Infrastructure.Caching;
using Infrastructure.Identity;
using Infrastructure.Imagenes;
using Infrastructure.Notifications;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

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

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.SecretKey) && Encoding.UTF8.GetByteCount(o.SecretKey) >= 32,
                "Error crítico de seguridad: 'Jwt:SecretKey' no está configurado o tiene menos de 32 bytes.")
            .Validate(
                o => o.AccessTokenMinutes is > 0 and <= 60,
                "Jwt:AccessTokenMinutes debe estar entre 1 y 60 minutos.")
            .Validate(
                o => o.RefreshTokenDays is > 0 and <= 30,
                "Jwt:RefreshTokenDays debe estar entre 1 y 30 días.")
            .ValidateOnStart();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromHours(1);
        });

        services.Configure<CorreoOptions>(configuration.GetSection(CorreoOptions.SectionName));

        services.AddOptions<RecuperacionContrasenaOptions>()
            .BindConfiguration(RecuperacionContrasenaOptions.SectionName)
            .Validate(
                o => Uri.TryCreate(o.FrontendBaseUrl, UriKind.Absolute, out _),
                "Correo:FrontendBaseUrl debe ser una URL absoluta válida (ej. http://localhost:5000).")
            .ValidateOnStart();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IJwtGenerator, GeneradorJwt>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IServicioCorreo, SmtpServicioCorreo>();
        services.AddScoped<IPerfilUsuarioReadRepository, PerfilUsuarioReadRepository>();
        services.AddScoped<IPerfilUsuarioWriteService, PerfilUsuarioWriteService>();

        services.AddAlmacenamientoArchivos(configuration);
        services.Configure<ProcesamientoImagenesOptions>(configuration.GetSection(ProcesamientoImagenesOptions.SectionName));
        services.AddSingleton<IProcesadorImagenes, ProcesadorImagenesSkia>();
        services.AddScoped<IServicioSms, SimuladorServicioSms>();
        services.AddScoped<IVerificacionContactoRepository, VerificacionContactoRepository>();

        services.AddMemoryCache();
        services.AddScoped<ICatalogosPublicacionReadRepository, CatalogosPublicacionReadRepository>();
        // Requiere que AddApplication() haya registrado IObtenerCatalogosPublicacion antes.
        services.Decorar<IObtenerCatalogosPublicacion, ObtenerCatalogosPublicacionCacheado>();

        // HU-15.5: precios configurables con caché de 10 min y auditoría HU-15.1.
        services.AddScoped<IConfiguracionPrecioRepository, ConfiguracionPrecioRepository>();
        services.AddScoped<IRegistroAuditoriaAdmin, RegistroAuditoriaAdmin>();

        // HU-05.1: pedidos.
        services.AddScoped<IPedidoWriteRepository, PedidoWriteRepository>();
        services.AddScoped<IHistorialPedidosReadRepository, HistorialPedidosReadRepository>();
        services.AddScoped<IOfertaRepository, OfertaRepository>();
        // HU-07.2: provisional hasta que el chat (HU-07.1) esté en main.

        // HU-15.1: consultas de administración, detalle de auditoría por solicitud y destacados.
        services.AddScoped<IContextoAuditoriaAdmin, ContextoAuditoriaAdmin>();
        services.AddScoped<IUsuariosAdminReadRepository, UsuariosAdminReadRepository>();
        services.AddScoped<IPublicacionesAdminReadRepository, PublicacionesAdminReadRepository>();
        services.AddScoped<IPedidosAdminReadRepository, PedidosAdminReadRepository>();
        services.AddScoped<ITransaccionesAdminReadRepository, TransaccionesAdminReadRepository>();
        services.AddScoped<IAuditoriaAdminReadRepository, AuditoriaAdminReadRepository>();
        services.AddScoped<IDestacadoWriteRepository, DestacadoWriteRepository>();
        services.AddSingleton<IInvalidadorCachePrecios, InvalidadorCachePrecios>();
        // Requiere que AddApplication() haya registrado IProveedorPrecios antes.
        services.Decorar<IProveedorPrecios, ProveedorPreciosCacheado>();

        services.AddScoped<IPublicacionWriteRepository, PublicacionWriteRepository>();
        services.AddScoped<ICupoPublicacionesReadRepository, CupoPublicacionesReadRepository>();
        services.AddScoped<IMisPublicacionesReadRepository, MisPublicacionesReadRepository>();
        services.AddScoped<IDetallePublicacionRepository, DetallePublicacionRepository>();
        services.AddScoped<IPedidoReadRepository, PedidoReadRepository>();
        services.AddScoped<IResenaRepository, ResenaRepository>();
        services.AddScoped<IResumenCalificacionesService, ResumenCalificacionesService>();
        services.AddScoped<IBusquedaPublicacionesReadRepository, BusquedaPublicacionesReadRepository>();
        services.AddScoped<IExplorarReadRepository, ExplorarReadRepository>();
        services.AddScoped<IAsignadorRolesUsuario, AsignadorRolesUsuario>();
        services.AddScoped<IResumenVendedorReadRepository, ResumenVendedorReadRepository>();

        // HU-10.1: pagos por comprobante y alerta a moderación tras 48 h sin respuesta.
        services.AddScoped<IPagoWriteRepository, PagoWriteRepository>();
        services.AddScoped<IPagoReadRepository, PagoReadRepository>();
        services.AddScoped<IPagosSinRespuestaReadRepository, PagosSinRespuestaReadRepository>();
        services.AddScoped<INotificacionWriteRepository, NotificacionWriteRepository>();

        // HU-14.1: eventos de dominio y notificaciones por canal.
        services.AddScoped<IPublicadorEventos, PublicadorEventos>();
        services.AddScoped<INotificacionReadRepository, NotificacionReadRepository>();
        services.AddScoped<IPreferenciaNotificacionReadRepository, PreferenciaNotificacionReadRepository>();
        services.AddScoped<IPreferenciaNotificacionWriteRepository, PreferenciaNotificacionWriteRepository>();
        services.AddSignalR();
        services.AddScoped<IEnviadorNotificacion, EnviadorNotificacionTiempoReal>();
        services.AddScoped<IEnviadorNotificacion, EnviadorNotificacionCorreo>();

        // HU-03.4: lista de deseos y alertas de búsqueda.
        services.AddScoped<IListaDeseosRepository, ListaDeseosRepository>();
        services.AddScoped<IListaDeseosReadRepository, ListaDeseosReadRepository>();
        services.AddScoped<IAlertaBusquedaRepository, AlertaBusquedaRepository>();

        // HU-04.2: verificación de artículos.
        services.AddScoped<ISolicitudVerificacionRepository, SolicitudVerificacionRepository>();
        services.AddScoped<IReporteVerificacionRepository, ReporteVerificacionRepository>();
        services.AddScoped<IVerificacionesReadRepository, VerificacionesReadRepository>();

        // HU-07.1: chat (ChatHub se mapea en Program.cs).
        services.AddScoped<IConversacionRepository, ConversacionRepository>();
        services.AddScoped<IMensajeRepository, MensajeRepository>();
        services.AddScoped<IConversacionesReadRepository, ConversacionesReadRepository>();
        services.AddScoped<IDifusorMensajesChat, DifusorMensajesChatSignalR>();

        // HU-07.3: bloqueos y palabras de riesgo (cacheadas 10 min).
        services.AddScoped<IBloqueoRepository, BloqueoRepository>();
        services.AddScoped<IBloqueosReadRepository, BloqueosReadRepository>();

        // HU-08.2: reportes.
        services.AddScoped<IReporteRepository, ReporteRepository>();
        services.AddScoped<IPalabrasRiesgoProvider, PalabrasRiesgoProvider>();
        services.Decorar<IPalabrasRiesgoProvider, PalabrasRiesgoProviderCacheado>();

        services.AddScoped<IAlertasCoincidentesReadRepository, AlertasCoincidentesReadRepository>();

        // HU-14.2: dispositivos y canal Push (Firebase Cloud Messaging; Simulador por defecto).
        services.AddScoped<IDispositivoRepository, DispositivoRepository>();
        services.AddServicioPush(configuration);
        services.AddScoped<IEnviadorNotificacion, EnviadorNotificacionPush>();

        services.AddOptions<AlertasPagosOptions>()
            .BindConfiguration(AlertasPagosOptions.SectionName)
            .Validate(o => o.IntervaloMinutos is > 0 and <= 1440, "AlertasPagos:IntervaloMinutos debe estar entre 1 y 1440.")
            .ValidateOnStart();
        services.AddHostedService<AlertasPagosSinRespuestaWorker>();

        services.AddOptions<CompletarPedidosOptions>()
            .BindConfiguration(CompletarPedidosOptions.SectionName)
            .Validate(o => o.IntervaloMinutos is > 0 and <= 1440, "CompletarPedidos:IntervaloMinutos debe estar entre 1 y 1440.")
            .ValidateOnStart();
        services.AddHostedService<CompletarPedidosWorker>();

        services.AddOptions<VencerOfertasOptions>()
            .BindConfiguration(VencerOfertasOptions.SectionName)
            .Validate(o => o.IntervaloMinutos is > 0 and <= 1440, "VencerOfertas:IntervaloMinutos debe estar entre 1 y 1440.")
            .ValidateOnStart();
        services.AddHostedService<VencerOfertasWorker>();
        return services;
    }
}
