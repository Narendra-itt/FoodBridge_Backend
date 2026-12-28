namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents configurable food-safety maximum holding period policy data by food category.
/// </summary>
public class FoodSafetyPolicy
{
    protected FoodSafetyPolicy()
    {
        FoodCategory = string.Empty;
    }

    public FoodSafetyPolicy(
        Guid policyId,
        string foodCategory,
        int maxHoldingHours,
        DateTimeOffset effectiveFrom,
        bool isActive = true)
    {
        if (policyId == Guid.Empty)
            throw new ArgumentException("Policy ID cannot be empty.", nameof(policyId));
        if (string.IsNullOrWhiteSpace(foodCategory))
            throw new ArgumentException("Food category is required.", nameof(foodCategory));
        if (maxHoldingHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHoldingHours), "Max holding hours must be greater than zero.");

        PolicyId = policyId;
        FoodCategory = foodCategory.Trim();
        MaxHoldingHours = maxHoldingHours;
        EffectiveFrom = effectiveFrom;
        IsActive = isActive;
    }

    public Guid PolicyId { get; private set; }
    public string FoodCategory { get; private set; }
    public int MaxHoldingHours { get; private set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(int maxHoldingHours, bool isActive)
    {
        if (maxHoldingHours <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHoldingHours), "Max holding hours must be greater than zero.");

        MaxHoldingHours = maxHoldingHours;
        IsActive = isActive;
    }
}
