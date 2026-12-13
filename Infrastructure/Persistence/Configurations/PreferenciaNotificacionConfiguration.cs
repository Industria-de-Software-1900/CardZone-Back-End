using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla preferencia_notificacion (HU-14.1 la edita; HU-14.2 solo la consulta).</summary>
public class PreferenciaNotificacionConfiguration : IEntityTypeConfiguration<PreferenciaNotificacion>
{
    public void Configure(EntityTypeBuilder<PreferenciaNotificacion> builder)
    {
        builder.ToTable("preferencia_notificacion");

        builder.HasKey(p => new { p.UsuarioId, p.Tipo, p.Canal });

        builder.Property(p => p.Tipo).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Canal).HasMaxLength(6).IsRequired();
        builder.Property(p => p.Activa).IsRequired();
    }
}
