using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class CrossTenantTransferConfiguration : IEntityTypeConfiguration<CrossTenantTransfer>
{
    public void Configure(EntityTypeBuilder<CrossTenantTransfer> builder)
    {
        builder.ToTable("cross_tenant_transfers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(c => c.SourceTenantId).HasColumnName("source_tenant_id").IsRequired();
        builder.Property(c => c.SourceAccountId).HasColumnName("source_account_id").IsRequired();
        builder.Property(c => c.DestTenantId).HasColumnName("dest_tenant_id").IsRequired();
        builder.Property(c => c.DestAccountNumber).HasColumnName("dest_account_number").IsRequired().HasMaxLength(50);
        builder.Property(c => c.Amount).HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(c => c.SourceCurrency).HasColumnName("source_currency").IsRequired().HasMaxLength(10);
        builder.Property(c => c.DestCurrency).HasColumnName("dest_currency").IsRequired().HasMaxLength(10);
        builder.Property(c => c.ExchangeRate).HasColumnName("exchange_rate").HasColumnType("numeric(18,6)");
        builder.Property(c => c.Commission).HasColumnName("commission").HasColumnType("numeric(18,2)");
        builder.Property(c => c.Status).HasColumnName("status").IsRequired().HasMaxLength(20).HasDefaultValue("success");
        builder.Property(c => c.Description).HasColumnName("description");
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");
    }
}
