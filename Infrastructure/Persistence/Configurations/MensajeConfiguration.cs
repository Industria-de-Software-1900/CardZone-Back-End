using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla mensaje ([DB] HU-07.1, marcado_riesgo de HU-07.3).</summary>
public class MensajeConfiguration : IEntityTypeConfiguration<Mensaje>
{
    public void Configure(EntityTypeBuilder<Mensaje> builder)
    {
        builder.ToTable("mensaje");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();

        builder.Property(m => m.Texto).HasMaxLength(Mensaje.LongitudMaximaTextoColumna);
        builder.Property(m => m.FotoUrl).HasMaxLength(Mensaje.LongitudMaximaFotoUrl);
        builder.Property(m => m.MarcadoRiesgo).IsRequired();
        builder.Property(m => m.EnviadoEn).IsRequired();

        builder.HasOne<Conversacion>()
            .WithMany()
            .HasForeignKey(m => m.ConversacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(m => m.AutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.ConversacionId, m.EnviadoEn })
            .HasDatabaseName("ix_mensaje_conversacion_fecha");
    }
}
