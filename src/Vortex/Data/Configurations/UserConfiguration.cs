using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(u => u.Email).HasColumnName("email").IsRequired().HasMaxLength(256);
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(u => u.FirstName).HasColumnName("first_name").IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).HasColumnName("last_name").IsRequired().HasMaxLength(100);
        // DB stores lowercase ('admin','client')
        builder.Property(u => u.Role).HasColumnName("role")
            .HasConversion(v => v.ToString().ToLower(), v => Enum.Parse<UserRole>(v, true));
        builder.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).HasColumnName("created_at");
        builder.Property(u => u.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(u => u.Accounts).WithOne(a => a.User).HasForeignKey(a => a.UserId);
    }
}
