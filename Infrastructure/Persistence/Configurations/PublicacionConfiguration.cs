using System;
using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace Infrastructure.Persistence.Configurations;

public class PublicacionConfiguration: IEntityTypeConfiguration<Publicacion>
{
    /// <summary>Nombre de la propiedad sombra de publicacion.busqueda_vector (HU-03.2).</summary>
    public const string BusquedaVector = "BusquedaVector";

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

        // GENERATED ALWAYS en el script: propiedad sombra de solo lectura para no acoplar Core a Npgsql.
        var busquedaVector = builder.Property<NpgsqlTsVector>(BusquedaVector)
            .ValueGeneratedOnAddOrUpdate();
        busquedaVector.Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        busquedaVector.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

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