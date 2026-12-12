using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla notificacion.</summary>
public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("notificacion");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedOnAdd();

        builder.Property(n => n.UsuarioId).IsRequired();
        builder.Property(n => n.Tipo).HasMaxLength(30).IsRequired();
        builder.Property(n => n.Titulo).HasMaxLength(120).IsRequired();
        builder.Property(n => n.Texto).HasMaxLength(300).IsRequired();
        builder.Property(n => n.Enlace).HasMaxLength(200);
        builder.Property(n => n.CreadaEn).IsRequired();

        builder.HasIndex(n => new { n.UsuarioId, n.LeidaEn, n.CreadaEn })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_notificacion_usuario");
    }
}
