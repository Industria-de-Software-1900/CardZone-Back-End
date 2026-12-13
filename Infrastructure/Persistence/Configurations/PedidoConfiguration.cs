using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Tabla pedido ([DB] HU-05.1, HU-05.2).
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

        builder.Property(p => p.Precio).HasPrecision(12, 2).IsRequired();
        builder.Property(p => p.CostoEntrega).HasPrecision(12, 2).IsRequired();
        builder.Property(p => p.TipoEntrega).HasMaxLength(12).IsRequired();
        builder.Property(p => p.PuntoEncuentro).HasMaxLength(200);
        builder.Property(p => p.NumeroGuia).HasMaxLength(Pedido.LongitudMaximaNumeroGuia);
        builder.Property(p => p.GuiaEnvioUrl).HasMaxLength(Pedido.LongitudMaximaGuiaUrl);
        builder.HasIndex(p => p.OfertaId).IsUnique();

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
