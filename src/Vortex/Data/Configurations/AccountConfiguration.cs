using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(a => a.UserId).HasColumnName("user_id");
        builder.Property(a => a.AccountNumber).HasColumnName("account_number").HasMaxLength(20).IsRequired();
        builder.HasIndex(a => a.AccountNumber).IsUnique().HasDatabaseName("uq_accounts_number");
        builder.Property(a => a.Currency).HasColumnName("currency").HasConversion<string>();
        builder.Property(a => a.Balance).HasColumnName("balance").HasColumnType("numeric(18,4)");
        // DB stores lowercase ('active','inactive','blocked') — normalize on write
        builder.Property(a => a.Status).HasColumnName("status")
            .HasConversion(v => v.ToString().ToLower(), v => Enum.Parse<AccountStatus>(v, true));
        builder.Property(a => a.CreatedAt).HasColumnName("created_at");
        builder.Property(a => a.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(a => a.SourceTransactions).WithOne(t => t.SourceAccount).HasForeignKey(t => t.SourceAccountId);
        builder.HasMany(a => a.DestTransactions).WithOne(t => t.DestAccount).HasForeignKey(t => t.DestAccountId);
    }
}
