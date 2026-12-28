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

        var seedDate = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        builder.HasData(
            new FoodSafetyPolicy(Guid.Parse("11111111-1111-1111-1111-111111111101"), "PreparedMeals", 4, seedDate, true),
            new FoodSafetyPolicy(Guid.Parse("11111111-1111-1111-1111-111111111102"), "BakedGoods", 24, seedDate, true),
            new FoodSafetyPolicy(Guid.Parse("11111111-1111-1111-1111-111111111103"), "FreshProduce", 24, seedDate, true),
            new FoodSafetyPolicy(Guid.Parse("11111111-1111-1111-1111-111111111104"), "PackagedDryGoods", 72, seedDate, true));
    }
}
