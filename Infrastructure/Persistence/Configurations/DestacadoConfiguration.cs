using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla destacado ([DB] HU-11.1).</summary>
public class DestacadoConfiguration : IEntityTypeConfiguration<Destacado>
{
    public void Configure(EntityTypeBuilder<Destacado> builder)
    {
        builder.ToTable("destacado");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedOnAdd();
        builder.Property(d => d.Estado).HasMaxLength(12).IsRequired();

        builder.HasIndex(d => d.TransaccionId).IsUnique();
        builder.HasIndex(d => new { d.Estado, d.Fin }).HasDatabaseName("ix_destacado_estado_fin");

        builder.HasOne<Publicacion>().WithMany().HasForeignKey(d => d.PublicacionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PaqueteDestacado>().WithMany().HasForeignKey(d => d.PaqueteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Transaccion>().WithMany().HasForeignKey(d => d.TransaccionId).OnDelete(DeleteBehavior.Restrict);
    }
}
