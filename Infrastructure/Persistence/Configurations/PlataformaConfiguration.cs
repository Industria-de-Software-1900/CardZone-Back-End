using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PlataformaConfiguration : IEntityTypeConfiguration<Plataforma>
{
    public void Configure(EntityTypeBuilder<Plataforma> builder)
    {
        builder.ToTable("plataforma");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedOnAdd();

        builder.Property(p => p.Nombre)
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(p => p.Activo)
            .IsRequired();

        builder.HasIndex(p => p.Nombre)
            .IsUnique();
    }
}
