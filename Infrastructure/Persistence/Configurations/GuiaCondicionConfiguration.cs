using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class GuiaCondicionConfiguration : IEntityTypeConfiguration<GuiaCondicion>
{
    public void Configure(EntityTypeBuilder<GuiaCondicion> builder)
    {
        builder.ToTable("guia_condicion");

        builder.HasKey(g => new { g.Tipo, g.Codigo });

        builder.Property(g => g.Tipo)
            .HasConversion<string>()
            .HasMaxLength(12)
            .IsRequired();

        builder.Property(g => g.Codigo)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(g => g.Nombre)
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(g => g.Descripcion)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(g => g.FotoUrl)
            .HasMaxLength(500);

        builder.Property(g => g.Orden)
            .IsRequired();
    }
}
