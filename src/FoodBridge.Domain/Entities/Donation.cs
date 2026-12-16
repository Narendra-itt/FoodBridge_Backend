using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a surplus food donation listing published by a verified donor.
/// </summary>
public class Donation
{
    private readonly List<DonationRequest> _donationRequests = [];

    protected Donation()
    {
        FoodName = string.Empty;
        Category = string.Empty;
        DietType = string.Empty;
        Unit = string.Empty;
        RowVersion = [];
    }

    public Donation(
        Guid donationId,
        Guid donorId,
        Guid locationId,
        string foodName,
        string category,
        string dietType,
        decimal quantity,
        string unit,
        DateTimeOffset preparedAt,
        DateTimeOffset safeUntil,
        DateTimeOffset pickupStart,
        DateTimeOffset pickupDeadline,
        DonationStatus status = DonationStatus.Draft)
    {
        if (donationId == Guid.Empty)
            throw new ArgumentException("Donation ID cannot be empty.", nameof(donationId));
        if (donorId == Guid.Empty)
            throw new ArgumentException("Donor ID cannot be empty.", nameof(donorId));
        if (locationId == Guid.Empty)
            throw new ArgumentException("Location ID cannot be empty.", nameof(locationId));
        if (string.IsNullOrWhiteSpace(foodName))
            throw new ArgumentException("Food name is required.", nameof(foodName));
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));
        if (string.IsNullOrWhiteSpace(dietType))
            throw new ArgumentException("Diet type is required.", nameof(dietType));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("Unit is required.", nameof(unit));
        if (pickupDeadline <= pickupStart)
            throw new ArgumentException("Pickup deadline must be later than pickup start.", nameof(pickupDeadline));
        if (pickupDeadline > safeUntil)
            throw new ArgumentException("Pickup deadline cannot exceed safe-until timestamp.", nameof(pickupDeadline));

        DonationId = donationId;
        DonorId = donorId;
        LocationId = locationId;
        FoodName = foodName.Trim();
        Category = category.Trim();
        DietType = dietType.Trim();
        Quantity = quantity;
        Unit = unit.Trim();
        PreparedAt = preparedAt;
        SafeUntil = safeUntil;
        PickupStart = pickupStart;
        PickupDeadline = pickupDeadline;
        Status = status;
        RowVersion = [];
    }

    public Guid DonationId { get; private set; }
    public Guid DonorId { get; private set; }
    public Guid LocationId { get; private set; }
    public string FoodName { get; private set; }
    public string Category { get; private set; }
    public string DietType { get; private set; }
    public decimal Quantity { get; private set; }
    public string Unit { get; private set; }
    public DateTimeOffset PreparedAt { get; private set; }
    public DateTimeOffset SafeUntil { get; private set; }
    public DateTimeOffset PickupStart { get; private set; }
    public DateTimeOffset PickupDeadline { get; private set; }
    public DonationStatus Status { get; private set; }
    public byte[] RowVersion { get; private set; }

    public Donor Donor { get; private set; } = null!;
    public Location Location { get; private set; } = null!;
    public IReadOnlyCollection<DonationRequest> DonationRequests => _donationRequests.AsReadOnly();
}
