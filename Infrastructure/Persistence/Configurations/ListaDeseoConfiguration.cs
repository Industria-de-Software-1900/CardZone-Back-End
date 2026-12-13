using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Tabla lista_deseos ([DB] HU-03.4).</summary>
public class ListaDeseoConfiguration : IEntityTypeConfiguration<ListaDeseo>
{
    public void Configure(EntityTypeBuilder<ListaDeseo> builder)
    {
        builder.ToTable("lista_deseos");

        builder.HasKey(d => new { d.UsuarioId, d.PublicacionId });
        builder.Property(d => d.CreadoEn).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(d => d.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Publicacion>()
            .WithMany()
            .HasForeignKey(d => d.PublicacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
