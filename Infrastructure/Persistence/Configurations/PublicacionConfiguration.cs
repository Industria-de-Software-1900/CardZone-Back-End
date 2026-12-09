using System;
using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PublicacionConfiguration: IEntityTypeConfiguration<Publicacion>
{
    public void Configure(EntityTypeBuilder<Publicacion> builder)
    {
        builder.ToTable("publicacion");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TipoCondicion)
            .HasMaxLength(12)
            .IsRequired();

        builder.Property(p => p.Titulo)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(p => p.Descripcion)
            .HasMaxLength(1000);

        builder.Property(p => p.CondicionDeclarada)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.CondicionVerificada)
            .HasMaxLength(20);

        builder.Property(p => p.Precio)
            .HasPrecision(12, 2);

        builder.Property(p => p.Modalidad)
            .HasMaxLength(15)
            .IsRequired();

        builder.Property(p => p.MetodosPago)
            .HasColumnType("text[]")
            .IsRequired();

        builder.Property(p => p.TipoEntrega)
            .HasColumnType("text[]")
            .IsRequired();

        builder.Property(p => p.CostoEnvio)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(p => p.Ciudad)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(p => p.Estado)
            .HasMaxLength(15)
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Fotos)
            .WithOne(f => f.Publicacion)
            .HasForeignKey(f => f.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.DetalleTcg)
            .WithOne(d => d.Publicacion)
            .HasForeignKey<DetalleTcg>(d => d.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.DetalleVideojuego)
            .WithOne(d => d.Publicacion)
            .HasForeignKey<DetalleVideojuego>(d => d.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }

}