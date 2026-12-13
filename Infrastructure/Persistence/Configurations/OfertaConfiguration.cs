using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>HU-07.2: cada fila es una ronda; las contraofertas se encadenan por oferta_padre_id.</summary>
public class OfertaConfiguration : IEntityTypeConfiguration<Oferta>
{
    public void Configure(EntityTypeBuilder<Oferta> builder)
    {
        builder.ToTable("oferta");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedOnAdd();

        builder.Property(o => o.Monto).HasPrecision(12, 2).IsRequired();
        builder.Property(o => o.Estado).HasMaxLength(15).IsRequired();
        builder.Property(o => o.CreadaEn).IsRequired();
        builder.Property(o => o.RespondidaEn);

        builder.HasOne<Conversacion>()
            .WithMany()
            .HasForeignKey(o => o.ConversacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(o => o.AutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Oferta>()
            .WithMany()
            .HasForeignKey(o => o.OfertaPadreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => new { o.ConversacionId, o.CreadaEn }).HasDatabaseName("ix_oferta_conversacion");
        builder.HasIndex(o => o.CreadaEn)
            .HasDatabaseName("ix_oferta_pendiente")
            .HasFilter("estado = 'Pendiente'");
    }
}
