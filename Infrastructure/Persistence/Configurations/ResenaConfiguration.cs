using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Mapeo de la tabla resena (HU-08.1); las columnas salen del nombre de cada propiedad en snake_case.</summary>
public class ResenaConfiguration : IEntityTypeConfiguration<Resena>
{
    public void Configure(EntityTypeBuilder<Resena> builder)
    {
        builder.ToTable("resena");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.RolCalificado).HasMaxLength(10).IsRequired();
        builder.Property(r => r.Estrellas).IsRequired();
        builder.Property(r => r.Comentario).HasMaxLength(Resena.ComentarioMaximo);

        // Una sola reseña por autor y pedido (uq_resena_pedido_autor).
        builder.HasIndex(r => new { r.PedidoId, r.AutorId })
            .IsUnique()
            .HasDatabaseName("uq_resena_pedido_autor");

        builder.HasOne<Pedido>()
            .WithMany()
            .HasForeignKey(r => r.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.AutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.CalificadoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
