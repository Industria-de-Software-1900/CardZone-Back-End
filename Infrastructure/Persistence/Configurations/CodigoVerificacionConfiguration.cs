using System;
using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class CodigoVerificacionConfiguration :IEntityTypeConfiguration<CodigoVerificacion>
{
    public void Configure(EntityTypeBuilder<CodigoVerificacion> builder)
    {
        builder.ToTable("codigo_verificacion");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Canal)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(c => c.CodigoHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(c => c.Intentos)
            .IsRequired();

        builder.HasIndex(c => new { c.UsuarioId, c.Canal });

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
