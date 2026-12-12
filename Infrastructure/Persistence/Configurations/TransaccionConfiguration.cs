using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla transaccion ([DB] HU-10.1). moneda no se mapea: queda con su DEFAULT 'HNL'.</summary>
public class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("transaccion");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedOnAdd();

        builder.Property(t => t.UsuarioId).IsRequired();
        builder.Property(t => t.Concepto).HasMaxLength(15).IsRequired();
        builder.Property(t => t.Monto).HasPrecision(12, 2).IsRequired();
        builder.Property(t => t.Metodo).HasMaxLength(15).IsRequired();
        builder.Property(t => t.Estado).HasMaxLength(20).IsRequired();
        builder.Property(t => t.ComprobanteUrl).HasMaxLength(500);
        builder.Property(t => t.CreadaEn).IsRequired();

        builder.HasOne<Pedido>()
            .WithMany()
            .HasForeignKey(t => t.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.PedidoId).HasDatabaseName("ix_transaccion_pedido");
    }
}
