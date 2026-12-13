using Application.Common.Interfaces;
using Core.Entities;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CardZone.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IUnitOfWork
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<CodigoVerificacion> CodigosVerificacion => Set<CodigoVerificacion>();
    public DbSet<Publicacion> Publicaciones => Set<Publicacion>();
    public DbSet<FotoPublicacion> FotosPublicacion => Set<FotoPublicacion>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Juego> Juegos => Set<Juego>();
    public DbSet<Plataforma> Plataformas => Set<Plataforma>();
    public DbSet<GuiaCondicion> GuiaCondiciones => Set<GuiaCondicion>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<Resena> Resenas => Set<Resena>();
    public DbSet<ConfiguracionPrecio> ConfiguracionesPrecio => Set<ConfiguracionPrecio>();
    public DbSet<AccionAdmin> AccionesAdmin => Set<AccionAdmin>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    public DbSet<HistorialEstadoPedido> HistorialEstadosPedido => Set<HistorialEstadoPedido>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<ListaDeseo> Deseos => Set<ListaDeseo>();
    public DbSet<AlertaBusqueda> AlertasBusqueda => Set<AlertaBusqueda>();
    public DbSet<SolicitudVerificacion> SolicitudesVerificacion => Set<SolicitudVerificacion>();
    public DbSet<ReporteVerificacion> ReportesVerificacion => Set<ReporteVerificacion>();
    public DbSet<DispositivoUsuario> Dispositivos => Set<DispositivoUsuario>();
    public DbSet<PreferenciaNotificacion> PreferenciasNotificacion => Set<PreferenciaNotificacion>();
    public DbSet<Destacado> Destacados => Set<Destacado>();
    public DbSet<PaqueteDestacado> PaquetesDestacado => Set<PaqueteDestacado>();
    public DbSet<Conversacion> Conversaciones => Set<Conversacion>();
    public DbSet<Mensaje> Mensajes => Set<Mensaje>();
    public DbSet<Bloqueo> Bloqueos => Set<Bloqueo>();
    public DbSet<Reporte> Reportes => Set<Reporte>();
    public DbSet<PalabraRiesgo> PalabrasRiesgo => Set<PalabraRiesgo>();
    public DbSet<Oferta> Ofertas => Set<Oferta>();

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        // Reentrante: si ya hay una transacción abierta (p. ej. la del filtro de auditoría), se une a ella.
        if (Database.CurrentTransaction is not null)
        {
            await operation(cancellationToken);
            return;
        }

        var strategy = Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("cardzone");
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        builder.Entity<ApplicationRole>(entity =>
        {
            entity.ToTable("rol");
            entity.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");
        });

        builder.Entity<IdentityUserRole<Guid>>(entity =>
        {
            entity.ToTable("usuario_rol");
            entity.Property(ur => ur.UserId).HasColumnName("usuario_id");
            entity.Property(ur => ur.RoleId).HasColumnName("rol_id");
        });

        builder.Entity<IdentityUserClaim<Guid>>(entity =>
        {
            entity.ToTable("usuario_claim");
            entity.Property(uc => uc.UserId).HasColumnName("usuario_id");
        });

        builder.Entity<IdentityRoleClaim<Guid>>(entity =>
        {
            entity.ToTable("rol_claim");
            entity.Property(rc => rc.RoleId).HasColumnName("rol_id");
        });

        builder.Entity<IdentityUserLogin<Guid>>(entity =>
        {
            entity.ToTable("usuario_login");
            entity.Property(ul => ul.UserId).HasColumnName("usuario_id");
        });

        builder.Entity<IdentityUserToken<Guid>>(entity =>
        {
            entity.ToTable("usuario_token");
            entity.Property(ut => ut.UserId).HasColumnName("usuario_id");
        });
    }

    public DbSet<TokenRefresh> TokensRefresh => Set<TokenRefresh>();
}
