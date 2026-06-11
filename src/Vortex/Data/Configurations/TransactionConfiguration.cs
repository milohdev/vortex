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

        builder.Property(t => t.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(t => t.Type).HasColumnName("type").HasConversion<string>();
        builder.Property(t => t.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(t => t.OriginalAmount).HasColumnName("original_amount").HasColumnType("numeric(18,2)");
        builder.Property(t => t.OriginalCurrency).HasColumnName("original_currency").HasConversion<string>();
        builder.Property(t => t.ConvertedAmount).HasColumnName("converted_amount").HasColumnType("numeric(18,2)");
        builder.Property(t => t.DestCurrency).HasColumnName("dest_currency").HasConversion<string>();
        builder.Property(t => t.ExchangeRate).HasColumnName("exchange_rate").HasColumnType("numeric(18,6)");
        builder.Property(t => t.Commission).HasColumnName("commission").HasColumnType("numeric(18,2)");
        builder.Property(t => t.SourceAccountId).HasColumnName("source_account_id");
        builder.Property(t => t.DestAccountId).HasColumnName("dest_account_id");
        builder.Property(t => t.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(t => t.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(256);
        builder.Property(t => t.CorrelationId).HasColumnName("correlation_id").HasMaxLength(256);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
    }
}
