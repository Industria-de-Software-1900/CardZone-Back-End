using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo parcial de pedido (lo que usan HU-02.4, HU-10.1 y HU-10.2); HU-05.1 lo completa.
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

        builder.Property(p => p.MetodoPago)
            .HasMaxLength(15)
            .IsRequired();

        // GENERATED ALWAYS AS (precio + costo_entrega) STORED: nunca se asigna.
        builder.Property(p => p.Total)
            .HasPrecision(12, 2)
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(p => p.CreadoEn).IsRequired();
        builder.Property(p => p.ActualizadoEn).IsRequired();

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(p => p.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.VendedorId, p.CreadoEn })
            .IsDescending(false, true)
            .HasDatabaseName("ix_pedido_vendedor");
    }
}
