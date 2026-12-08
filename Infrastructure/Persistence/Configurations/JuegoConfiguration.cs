using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class JuegoConfiguration : IEntityTypeConfiguration<Juego>
{
    public void Configure(EntityTypeBuilder<Juego> builder)
    {
        builder.ToTable("juego");

        builder.HasKey(j => j.Id);

        builder.Property(j => j.Id)
            .ValueGeneratedOnAdd();

        builder.Property(j => j.Nombre)
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(j => j.Activo)
            .IsRequired();

        builder.HasIndex(j => j.Nombre)
            .IsUnique();
    }
}
