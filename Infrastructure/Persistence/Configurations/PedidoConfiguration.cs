using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo parcial de pedido (solo lo que HU-02.4 consulta); HU-05.1 lo completa.
/// </summary>
public class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("pedido");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Estado)
            .HasMaxLength(16)
            .IsRequired();

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(p => p.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
