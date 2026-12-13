using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla oferta ([DB] HU-07.2).</summary>
public class OfertaConfiguration : IEntityTypeConfiguration<Oferta>
{
    public void Configure(EntityTypeBuilder<Oferta> builder)
    {
        builder.ToTable("oferta");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedOnAdd();

        builder.Property(o => o.Estado).HasMaxLength(15).IsRequired();
        builder.Property(o => o.Monto).HasPrecision(12, 2).IsRequired();
        builder.Property(o => o.CreadaEn).IsRequired();

        builder.HasOne<Oferta>()
            .WithMany()
            .HasForeignKey(o => o.OfertaPadreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => new { o.ConversacionId, o.CreadaEn }).HasDatabaseName("ix_oferta_conversacion");

        builder.HasOne<Conversacion>()
            .WithMany()
            .HasForeignKey(o => o.ConversacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
