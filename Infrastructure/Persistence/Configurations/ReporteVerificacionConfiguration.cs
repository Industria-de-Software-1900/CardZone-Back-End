using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla reporte_verificacion ([DB] HU-04.2).</summary>
public class ReporteVerificacionConfiguration : IEntityTypeConfiguration<ReporteVerificacion>
{
    public void Configure(EntityTypeBuilder<ReporteVerificacion> builder)
    {
        builder.ToTable("reporte_verificacion");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();

        builder.Property(r => r.CondicionAsignada).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Autenticidad).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(r => r.Notas).HasMaxLength(ReporteVerificacion.LongitudMaximaNotas);
        builder.Property(r => r.Fotos).HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.CreadoEn).IsRequired();

        builder.HasOne<SolicitudVerificacion>()
            .WithOne()
            .HasForeignKey<ReporteVerificacion>(r => r.SolicitudId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.SolicitudId).IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.VerificadorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
