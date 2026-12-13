using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla reporte ([DB] HU-08.2). objetivo_id apunta a usuario o publicacion según tipo_objetivo, así que no lleva FK.</summary>
public class ReporteConfiguration : IEntityTypeConfiguration<Reporte>
{
    public void Configure(EntityTypeBuilder<Reporte> builder)
    {
        builder.ToTable("reporte");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.TipoObjetivo).HasMaxLength(12).IsRequired();
        builder.Property(r => r.Motivo).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Comentario).HasMaxLength(Reporte.ComentarioMaximo);
        builder.Property(r => r.Estado).HasMaxLength(12).IsRequired();
        builder.Property(r => r.CreadoEn).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.AutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.ResueltoPor)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
