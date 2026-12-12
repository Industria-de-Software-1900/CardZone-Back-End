using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Mapeo parcial de oferta (lo que consulta HU-10.2); HU-07.2 lo completa.</summary>
public class OfertaConfiguration : IEntityTypeConfiguration<Oferta>
{
    public void Configure(EntityTypeBuilder<Oferta> builder)
    {
        builder.ToTable("oferta");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedOnAdd();

        builder.Property(o => o.Estado).HasMaxLength(15).IsRequired();

        builder.HasOne<Conversacion>()
            .WithMany()
            .HasForeignKey(o => o.ConversacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
