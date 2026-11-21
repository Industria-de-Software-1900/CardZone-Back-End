using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardZone.Infrastructure.Persistence.Configurations;

public class TokenRefreshConfiguration : IEntityTypeConfiguration<TokenRefresh>
{
    public void Configure(EntityTypeBuilder<TokenRefresh> builder)
    {
        builder.ToTable("token_refresh");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(t => t.Dispositivo).HasMaxLength(120);
        builder.HasIndex(t => t.TokenHash).IsUnique();
    }
}