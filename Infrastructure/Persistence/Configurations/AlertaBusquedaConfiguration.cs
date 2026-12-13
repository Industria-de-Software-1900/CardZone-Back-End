using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla alerta_busqueda ([DB] HU-03.4).</summary>
public class AlertaBusquedaConfiguration : IEntityTypeConfiguration<AlertaBusqueda>
{
    public void Configure(EntityTypeBuilder<AlertaBusqueda> builder)
    {
        builder.ToTable("alerta_busqueda");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();

        builder.Property(a => a.Texto).HasMaxLength(AlertaBusqueda.LongitudMaximaTexto);
        builder.Property(a => a.Filtros).HasColumnType("jsonb").IsRequired();
        builder.Property(a => a.PrecioMaximo).HasPrecision(12, 2);
        builder.Property(a => a.Activa).IsRequired();
        builder.Property(a => a.CreadoEn).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.UsuarioId)
            .HasFilter("activa")
            .HasDatabaseName("ix_alerta_busqueda_activa");
    }
}
