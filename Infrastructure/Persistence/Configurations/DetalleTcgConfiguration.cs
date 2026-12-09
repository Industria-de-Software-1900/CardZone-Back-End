using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class DetalleTcgConfiguration : IEntityTypeConfiguration<DetalleTcg>
{
    public void Configure(EntityTypeBuilder<DetalleTcg> builder)
    {
        builder.ToTable("detalle_tcg");

        builder.HasKey(d => d.PublicacionId);

        builder.Property(d => d.SetEdicion)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(d => d.NumeroCarta)
            .HasMaxLength(20);

        builder.Property(d => d.Idioma)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.Graduada)
            .IsRequired();

        builder.HasOne<Juego>()
            .WithMany()
            .HasForeignKey(d => d.JuegoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
