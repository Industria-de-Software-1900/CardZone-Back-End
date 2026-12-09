using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class DetalleVideojuegoConfiguration : IEntityTypeConfiguration<DetalleVideojuego>
{
    public void Configure(EntityTypeBuilder<DetalleVideojuego> builder)
    {
        builder.ToTable("detalle_videojuego");

        builder.HasKey(d => d.PublicacionId);

        builder.Property(d => d.Region)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.ContenidoCaja)
            .HasMaxLength(200);

        builder.HasOne<Plataforma>()
            .WithMany()
            .HasForeignKey(d => d.PlataformaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
