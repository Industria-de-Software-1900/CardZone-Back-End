using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("categoria");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Codigo)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.Nombre)
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(c => c.Tipo)
            .HasConversion<string>()
            .HasMaxLength(12)
            .IsRequired();

        builder.Property(c => c.Orden)
            .IsRequired();

        builder.HasIndex(c => c.Codigo)
            .IsUnique();
    }
}
