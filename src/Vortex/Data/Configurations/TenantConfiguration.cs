using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Enums;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(t => t.Name).HasColumnName("name").IsRequired().HasMaxLength(200);
        builder.Property(t => t.Slug).HasColumnName("slug").IsRequired().HasMaxLength(100);
        builder.HasIndex(t => t.Slug).IsUnique();
        builder.Property(t => t.ConnectionString).HasColumnName("connection_string").IsRequired();
        builder.Property(t => t.MainCurrency).HasColumnName("main_currency").HasConversion<string>();
        builder.Property(t => t.MaxTransactionLimit).HasColumnName("max_transaction_limit").HasColumnType("numeric(18,4)");
        builder.Property(t => t.CommissionType)
            .HasColumnName("commission_type")
            .HasConversion(
                v => v == CommissionType.Fixed ? "fixed" : "percentage",
                v => v == "fixed" ? CommissionType.Fixed : CommissionType.Percentage);
        builder.Property(t => t.CommissionValue).HasColumnName("commission_value").HasColumnType("numeric(18,4)");
        builder.Property(t => t.ExchangeRates)
            .HasColumnName("exchange_rates")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<ExchangeRate>>(v, (JsonSerializerOptions?)null) ?? new()
            );
        builder.Property(t => t.WebhookUrl).HasColumnName("webhook_url").HasMaxLength(500);
        builder.Property(t => t.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");
    }
}
