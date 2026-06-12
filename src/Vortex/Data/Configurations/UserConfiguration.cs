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
        builder.Property(u => u.Email).HasColumnName("email").IsRequired().HasMaxLength(150);
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("uq_users_email");
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired().HasMaxLength(255);
        builder.Property(u => u.FirstName).HasColumnName("first_name").IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).HasColumnName("last_name").IsRequired().HasMaxLength(100);
        builder.Property(u => u.Role)
            .HasColumnName("role")
            .HasConversion(
                v => v == UserRole.Administrador ? "admin" : "client",
                v => v == "admin" ? UserRole.Administrador : UserRole.Cliente);
        builder.Property(u => u.DocumentNumber).HasColumnName("document_number").IsRequired().HasMaxLength(20);
        builder.HasIndex(u => u.DocumentNumber).IsUnique().HasDatabaseName("uq_users_document_number");
        builder.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).HasColumnName("created_at");
        builder.Property(u => u.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(u => u.Accounts).WithOne(a => a.User).HasForeignKey(a => a.UserId);
    }
}
