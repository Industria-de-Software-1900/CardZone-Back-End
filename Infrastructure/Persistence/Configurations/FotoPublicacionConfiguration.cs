using System;
using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class FotoPublicacionConfiguration : IEntityTypeConfiguration<FotoPublicacion>
{
    public void Configure(EntityTypeBuilder<FotoPublicacion> builder)
    {
        builder.ToTable("foto_publicacion");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Url)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(f => f.EsReverso)
            .IsRequired();

        builder.HasIndex(f => new { f.PublicacionId, f.Orden })
            .IsUnique();
    }
}