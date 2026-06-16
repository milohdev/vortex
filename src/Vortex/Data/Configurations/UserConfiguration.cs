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
                v => RoleToString(v),
                v => StringToRole(v));
        builder.Property(u => u.DocumentNumber).HasColumnName("document_number").IsRequired().HasMaxLength(20);
        builder.HasIndex(u => u.DocumentNumber).IsUnique().HasDatabaseName("uq_users_document_number");
        builder.Property(u => u.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).HasColumnName("created_at");
        builder.Property(u => u.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(u => u.Accounts).WithOne(a => a.User).HasForeignKey(a => a.UserId);
    }

    private static string RoleToString(UserRole role)
    {
        if (role == UserRole.Administrador) return "admin";
        if (role == UserRole.Cajero)        return "cajero";
        return "client";
    }

    private static UserRole StringToRole(string value)
    {
        if (value == "admin")  return UserRole.Administrador;
        if (value == "cajero") return UserRole.Cajero;
        return UserRole.Cliente;
    }
}
