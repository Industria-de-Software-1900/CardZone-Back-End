using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla palabra_riesgo ([DB] HU-07.3); los datos vienen de 02_seed_base.sql.</summary>
public class PalabraRiesgoConfiguration : IEntityTypeConfiguration<PalabraRiesgo>
{
    public void Configure(EntityTypeBuilder<PalabraRiesgo> builder)
    {
        builder.ToTable("palabra_riesgo");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Palabra).HasMaxLength(60).IsRequired();
        builder.HasIndex(p => p.Palabra).IsUnique();
        builder.Property(p => p.Activa).IsRequired();
    }
}
