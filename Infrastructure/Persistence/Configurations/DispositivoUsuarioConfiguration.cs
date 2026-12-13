using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla dispositivo_usuario (HU-14.2).</summary>
public class DispositivoUsuarioConfiguration : IEntityTypeConfiguration<DispositivoUsuario>
{
    public void Configure(EntityTypeBuilder<DispositivoUsuario> builder)
    {
        builder.ToTable("dispositivo_usuario");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedOnAdd();

        builder.Property(d => d.Token).HasMaxLength(DispositivoUsuario.TokenMaximo).IsRequired();
        builder.Property(d => d.Plataforma).HasMaxLength(10).IsRequired();
        builder.Property(d => d.UltimaVezVisto).IsRequired();

        builder.HasIndex(d => d.Token).IsUnique();
        builder.HasIndex(d => d.UsuarioId).HasDatabaseName("ix_dispositivo_usuario");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(d => d.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
