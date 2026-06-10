using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AccountNumber).HasMaxLength(20).IsRequired();
        builder.HasIndex(a => a.AccountNumber).IsUnique().HasDatabaseName("uq_accounts_number");

        builder.Property(a => a.Currency).HasColumnType("currency_type");
        builder.Property(a => a.Balance).HasColumnType("decimal(18,2)");
        builder.Property(a => a.Status).HasColumnType("account_status");
        builder.Property(a => a.CreatedAt).HasColumnType("timestamptz");
        builder.Property(a => a.UpdatedAt).HasColumnType("timestamptz");

        builder.HasIndex(a => a.UserId).HasDatabaseName("ix_accounts_user_id");
        builder.HasIndex(a => a.Status).HasDatabaseName("ix_accounts_status");
    }
}
