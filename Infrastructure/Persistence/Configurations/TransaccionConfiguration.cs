using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Mapeo parcial de transaccion (lo que consulta HU-10.2); HU-10.1 lo completa.</summary>
public class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("transaccion");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedOnAdd();

        builder.Property(t => t.Concepto).HasMaxLength(15).IsRequired();
        builder.Property(t => t.Estado).HasMaxLength(20).IsRequired();

        builder.HasOne<Pedido>()
            .WithMany()
            .HasForeignKey(t => t.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.PedidoId).HasDatabaseName("ix_transaccion_pedido");
    }
}
