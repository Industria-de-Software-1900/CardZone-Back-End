using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla paquete_destacado ([DB] HU-11.1), catálogo del seed.</summary>
public class PaqueteDestacadoConfiguration : IEntityTypeConfiguration<PaqueteDestacado>
{
    public void Configure(EntityTypeBuilder<PaqueteDestacado> builder)
    {
        builder.ToTable("paquete_destacado");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Nombre).HasMaxLength(40).IsRequired();
        builder.Property(p => p.ClavePrecio).HasMaxLength(40).IsRequired();
    }
}
