using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class MatchingConfigurationEntityConfig : IEntityTypeConfiguration<MatchingConfiguration>
{
    public void Configure(EntityTypeBuilder<MatchingConfiguration> builder)
    {
        builder.ToTable("MatchingConfigurations");

        builder.HasKey(m => m.ConfigurationId);

        builder.Property(m => m.DistanceWeight).IsRequired();
        builder.Property(m => m.CollectionAvailabilityWeight).IsRequired();
        builder.Property(m => m.QuantityWeight).IsRequired();
        builder.Property(m => m.FoodPreferenceWeight).IsRequired();
        builder.Property(m => m.PickupDeadlineWeight).IsRequired();
        builder.Property(m => m.ReliabilityWeight).IsRequired();
        builder.Property(m => m.UpdatedAt).IsRequired();
        builder.Property(m => m.IsActive).IsRequired();

        builder.HasData(new MatchingConfiguration(
            Guid.Parse("22222222-2222-2222-2222-222222222201"),
            distanceWeight: 25,
            collectionAvailabilityWeight: 20,
            quantityWeight: 20,
            foodPreferenceWeight: 15,
            pickupDeadlineWeight: 10,
            reliabilityWeight: 10,
            updatedAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            isActive: true));
    }
}
