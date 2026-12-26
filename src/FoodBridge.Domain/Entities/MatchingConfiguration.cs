namespace FoodBridge.Domain.Entities;

/// <summary>
/// Configurable scoring weights for the rule-based recipient matching engine.
/// </summary>
public class MatchingConfiguration
{
    protected MatchingConfiguration()
    {
    }

    public MatchingConfiguration(
        Guid configurationId,
        int distanceWeight,
        int collectionAvailabilityWeight,
        int quantityWeight,
        int foodPreferenceWeight,
        int pickupDeadlineWeight,
        int reliabilityWeight,
        DateTimeOffset updatedAt,
        bool isActive = true)
    {
        if (configurationId == Guid.Empty)
            throw new ArgumentException("Configuration ID cannot be empty.", nameof(configurationId));

        var total = distanceWeight + collectionAvailabilityWeight + quantityWeight +
                    foodPreferenceWeight + pickupDeadlineWeight + reliabilityWeight;
        if (total != 100)
            throw new ArgumentException("Matching weights must sum to 100.", nameof(distanceWeight));

        ConfigurationId = configurationId;
        DistanceWeight = distanceWeight;
        CollectionAvailabilityWeight = collectionAvailabilityWeight;
        QuantityWeight = quantityWeight;
        FoodPreferenceWeight = foodPreferenceWeight;
        PickupDeadlineWeight = pickupDeadlineWeight;
        ReliabilityWeight = reliabilityWeight;
        UpdatedAt = updatedAt;
        IsActive = isActive;
    }

    public Guid ConfigurationId { get; private set; }
    public int DistanceWeight { get; private set; }
    public int CollectionAvailabilityWeight { get; private set; }
    public int QuantityWeight { get; private set; }
    public int FoodPreferenceWeight { get; private set; }
    public int PickupDeadlineWeight { get; private set; }
    public int ReliabilityWeight { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public bool IsActive { get; private set; }
}
