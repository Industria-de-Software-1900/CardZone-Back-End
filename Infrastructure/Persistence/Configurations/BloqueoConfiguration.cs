using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla bloqueo ([DB] HU-07.3).</summary>
public class BloqueoConfiguration : IEntityTypeConfiguration<Bloqueo>
{
    public void Configure(EntityTypeBuilder<Bloqueo> builder)
    {
        builder.ToTable("bloqueo");

        builder.HasKey(b => new { b.UsuarioId, b.BloqueadoId });
        builder.Property(b => b.CreadoEn).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(b => b.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(b => b.BloqueadoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
