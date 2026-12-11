using Core.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class AccionAdminConfiguration : IEntityTypeConfiguration<AccionAdmin>
{
    public void Configure(EntityTypeBuilder<AccionAdmin> builder)
    {
        builder.ToTable("accion_admin");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();

        builder.Property(a => a.Accion).HasMaxLength(60).IsRequired();
        builder.Property(a => a.Entidad).HasMaxLength(60).IsRequired();
        builder.Property(a => a.EntidadId).HasMaxLength(60).IsRequired();
        builder.Property(a => a.Antes).HasColumnType("jsonb");
        builder.Property(a => a.Despues).HasColumnType("jsonb");
        builder.Property(a => a.Ip).HasColumnType("inet");
        builder.Property(a => a.Fecha).IsRequired();

        builder.HasIndex(a => a.EntidadId).HasDatabaseName("ix_accion_admin_entidad");
        builder.HasIndex(a => new { a.AdminId, a.Fecha })
            .IsDescending(false, true)
            .HasDatabaseName("ix_accion_admin_admin_fecha");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.AdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
