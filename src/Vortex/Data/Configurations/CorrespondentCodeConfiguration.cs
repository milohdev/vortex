using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vortex.Models;

namespace Vortex.Data.Configurations;

public class CorrespondentCodeConfiguration : IEntityTypeConfiguration<CorrespondentCode>
{
    public void Configure(EntityTypeBuilder<CorrespondentCode> builder)
    {
        builder.ToTable("correspondent_codes");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(c => c.Pin).HasColumnName("pin").IsRequired().HasMaxLength(6);
        builder.Property(c => c.UserId).HasColumnName("user_id");
        builder.Property(c => c.AccountId).HasColumnName("account_id");
        builder.Property(c => c.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
        builder.Property(c => c.Type).HasColumnName("type").IsRequired().HasMaxLength(20);
        builder.Property(c => c.IsUsed).HasColumnName("is_used").HasDefaultValue(false);
        builder.Property(c => c.ExpiresAt).HasColumnName("expires_at");
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");

        builder.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId);
        builder.HasOne(c => c.Account).WithMany().HasForeignKey(c => c.AccountId);
    }
}
