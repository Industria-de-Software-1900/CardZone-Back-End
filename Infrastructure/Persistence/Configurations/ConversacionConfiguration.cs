using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Mapeo parcial de conversacion (lo que consulta HU-10.2); HU-07.1 lo completa.</summary>
public class ConversacionConfiguration : IEntityTypeConfiguration<Conversacion>
{
    public void Configure(EntityTypeBuilder<Conversacion> builder)
    {
        builder.ToTable("conversacion");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(c => c.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.PublicacionId, c.CompradorId })
            .IsUnique()
            .HasDatabaseName("uq_conversacion_publicacion_comprador");
    }
}
