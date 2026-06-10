using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Type).HasColumnType("transaction_type");
        builder.Property(t => t.OriginalCurrency).HasColumnType("currency_type");
        builder.Property(t => t.DestCurrency).HasColumnType("currency_type");
        builder.Property(t => t.Status).HasColumnType("transaction_status");

        builder.Property(t => t.OriginalAmount).HasColumnType("decimal(18,2)");
        builder.Property(t => t.ConvertedAmount).HasColumnType("decimal(18,2)");
        builder.Property(t => t.ExchangeRate).HasColumnType("decimal(18,6)");
        builder.Property(t => t.Commission).HasColumnType("decimal(18,2)");

        builder.HasIndex(t => t.IdempotencyKey).IsUnique().HasDatabaseName("uq_transactions_idempotency");
        builder.Property(t => t.Description).HasMaxLength(255);
        builder.Property(t => t.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(t => t.SourceAccountId).HasDatabaseName("ix_transactions_source");
        builder.HasIndex(t => t.DestAccountId).HasDatabaseName("ix_transactions_dest");
        builder.HasIndex(t => t.CreatedAt).HasDatabaseName("ix_transactions_created");
        builder.HasIndex(t => t.Type).HasDatabaseName("ix_transactions_type");

        builder.HasOne(t => t.SourceAccount)
               .WithMany()
               .HasForeignKey(t => t.SourceAccountId)
               .HasConstraintName("fk_transactions_source")
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.DestAccount)
               .WithMany()
               .HasForeignKey(t => t.DestAccountId)
               .HasConstraintName("fk_transactions_dest")
               .OnDelete(DeleteBehavior.Restrict);
    }
}
