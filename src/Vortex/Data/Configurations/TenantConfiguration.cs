using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.Slug).HasMaxLength(50).IsRequired();
        builder.HasIndex(t => t.Slug).IsUnique().HasDatabaseName("uq_tenants_slug");

        builder.Property(t => t.MainCurrency).HasColumnType("currency_type");
        builder.Property(t => t.CommissionType).HasColumnType("commission_type");
        builder.Property(t => t.MaxTransactionLimit).HasColumnType("decimal(18,2)");
        builder.Property(t => t.CommissionValue).HasColumnType("decimal(18,4)");

        builder.Property(t => t.ExchangeRates)
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<ExchangeRate>>(v, (JsonSerializerOptions?)null) ?? new());

        builder.Property(t => t.WebhookUrl).HasMaxLength(500);
        builder.Property(t => t.ConnectionString).HasMaxLength(500).IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnType("timestamptz");
        builder.Property(t => t.UpdatedAt).HasColumnType("timestamptz");
    }
}
