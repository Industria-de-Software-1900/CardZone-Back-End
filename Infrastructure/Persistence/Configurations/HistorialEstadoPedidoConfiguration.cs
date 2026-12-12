using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla historial_estado_pedido ([DB] HU-05.2).</summary>
public class HistorialEstadoPedidoConfiguration : IEntityTypeConfiguration<HistorialEstadoPedido>
{
    public void Configure(EntityTypeBuilder<HistorialEstadoPedido> builder)
    {
        builder.ToTable("historial_estado_pedido");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedOnAdd();

        builder.Property(h => h.EstadoAnterior).HasMaxLength(16);
        builder.Property(h => h.EstadoNuevo).HasMaxLength(16).IsRequired();
        builder.Property(h => h.Nota).HasMaxLength(300);
        builder.Property(h => h.Fecha).IsRequired();

        builder.HasOne<Pedido>()
            .WithMany()
            .HasForeignKey(h => h.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => new { h.PedidoId, h.Fecha }).HasDatabaseName("ix_historial_estado_pedido");
    }
}
