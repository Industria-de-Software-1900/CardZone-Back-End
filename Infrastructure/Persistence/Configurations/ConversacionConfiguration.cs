using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla conversacion ([DB] HU-07.1).</summary>
public class ConversacionConfiguration : IEntityTypeConfiguration<Conversacion>
{
    public void Configure(EntityTypeBuilder<Conversacion> builder)
    {
        builder.ToTable("conversacion");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();

        builder.Property(c => c.CreadoEn).IsRequired();

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(c => c.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.CompradorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.PublicacionId, c.CompradorId })
            .IsUnique()
            .HasDatabaseName("uq_conversacion_publicacion_comprador");

        builder.HasIndex(c => new { c.CompradorId, c.UltimoMensajeEn })
            .IsDescending(false, true)
            .HasDatabaseName("ix_conversacion_comprador");

        builder.HasIndex(c => new { c.VendedorId, c.UltimoMensajeEn })
            .IsDescending(false, true)
            .HasDatabaseName("ix_conversacion_vendedor");
    }
}
