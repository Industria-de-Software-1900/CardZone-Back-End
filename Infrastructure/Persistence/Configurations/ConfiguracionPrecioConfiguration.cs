using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ConfiguracionPrecioConfiguration : IEntityTypeConfiguration<ConfiguracionPrecio>
{
    public void Configure(EntityTypeBuilder<ConfiguracionPrecio> builder)
    {
        builder.ToTable("configuracion_precio");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();

        builder.Property(p => p.Clave).HasMaxLength(40).IsRequired();
        builder.Property(p => p.Monto).HasPrecision(12, 2).IsRequired();
        builder.Property(p => p.Moneda).HasMaxLength(3).IsFixedLength().IsRequired();
        builder.Property(p => p.VigenteDesde).IsRequired();

        builder.HasIndex(p => new { p.Clave, p.VigenteDesde })
            .IsUnique()
            .HasDatabaseName("uq_configuracion_precio");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.CreadoPor)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
