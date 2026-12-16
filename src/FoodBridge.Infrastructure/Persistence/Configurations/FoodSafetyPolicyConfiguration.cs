using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class FoodSafetyPolicyConfiguration : IEntityTypeConfiguration<FoodSafetyPolicy>
{
    public void Configure(EntityTypeBuilder<FoodSafetyPolicy> builder)
    {
        builder.ToTable("FoodSafetyPolicies", table =>
        {
            table.HasCheckConstraint("CK_FoodSafetyPolicies_MaxHoldingHours_Positive", "[MaxHoldingHours] > 0");
        });

        builder.HasKey(p => p.PolicyId);

        builder.Property(p => p.FoodCategory)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.MaxHoldingHours)
            .IsRequired();

        builder.Property(p => p.EffectiveFrom)
            .IsRequired();

        builder.Property(p => p.IsActive)
            .IsRequired();

        builder.HasIndex(p => new { p.FoodCategory, p.IsActive, p.EffectiveFrom })
            .HasDatabaseName("IX_FoodSafetyPolicies_Category_Active_EffectiveFrom");
    }
}
