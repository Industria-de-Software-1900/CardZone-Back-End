using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla solicitud_verificacion ([DB] HU-04.2).</summary>
public class SolicitudVerificacionConfiguration : IEntityTypeConfiguration<SolicitudVerificacion>
{
    public void Configure(EntityTypeBuilder<SolicitudVerificacion> builder)
    {
        builder.ToTable("solicitud_verificacion");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();

        builder.Property(s => s.Estado).HasConversion<string>().HasMaxLength(12).IsRequired();
        builder.Property(s => s.CreadoEn).IsRequired();

        builder.Ignore(s => s.EstaAbierta);

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(s => s.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.SolicitanteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.AsignadoA)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => s.PublicacionId)
            .IsUnique()
            .HasFilter("estado IN ('Pendiente', 'EnRevision')")
            .HasDatabaseName("uq_solicitud_verificacion_abierta");
    }
}
