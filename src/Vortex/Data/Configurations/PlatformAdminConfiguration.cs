using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class PlatformAdminConfiguration : IEntityTypeConfiguration<PlatformAdmin>
{
    public void Configure(EntityTypeBuilder<PlatformAdmin> builder)
    {
        builder.ToTable("platform_admins");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
               .HasColumnName("id")
               .HasDefaultValueSql("gen_random_uuid()");
        builder.Property(p => p.Email)
               .HasColumnName("email")
               .IsRequired()
               .HasMaxLength(150);
        builder.HasIndex(p => p.Email)
               .IsUnique()
               .HasDatabaseName("uq_platform_admins_email");
        builder.Property(p => p.PasswordHash)
               .HasColumnName("password_hash")
               .IsRequired()
               .HasMaxLength(255);
        builder.Property(p => p.FirstName)
               .HasColumnName("first_name")
               .IsRequired()
               .HasMaxLength(100);
        builder.Property(p => p.LastName)
               .HasColumnName("last_name")
               .IsRequired()
               .HasMaxLength(100);
        builder.Property(p => p.IsActive)
               .HasColumnName("is_active")
               .HasDefaultValue(true);
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");
    }
}
