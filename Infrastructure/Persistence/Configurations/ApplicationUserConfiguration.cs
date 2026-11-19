using System;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("usuario");
        builder.Property(u => u.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(u => u.NombreUsuario).HasMaxLength(20).IsRequired();
        builder.Property(u => u.Ciudad).HasMaxLength(80).IsRequired();
        builder.Property(u => u.Plan).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(u => u.FotoUrl).HasMaxLength(500);
        builder.Property(u => u.Descripcion).HasMaxLength(300);
        builder.Property(u => u.PromedioVendedor).HasPrecision(3, 2);
        builder.Property(u => u.PromedioComprador).HasPrecision(3, 2);
    }
}
