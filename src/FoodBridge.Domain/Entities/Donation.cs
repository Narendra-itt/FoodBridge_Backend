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
        string? description = null,
        string? storageNotes = null,
        DonationStatus status = DonationStatus.Draft)
    {
        if (donationId == Guid.Empty)
            throw new ArgumentException("Donation ID cannot be empty.", nameof(donationId));
        if (donorId == Guid.Empty)
            throw new ArgumentException("Donor ID cannot be empty.", nameof(donorId));
        if (locationId == Guid.Empty)
            throw new ArgumentException("Location ID cannot be empty.", nameof(locationId));

        ValidateDetails(foodName, category, dietType, quantity, unit, safeUntil, pickupStart, pickupDeadline);

        DonationId = donationId;
        DonorId = donorId;
        LocationId = locationId;
        FoodName = foodName.Trim();
        Category = category.Trim();
        DietType = dietType.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        StorageNotes = string.IsNullOrWhiteSpace(storageNotes) ? null : storageNotes.Trim();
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
    public string? Description { get; private set; }
    public string? StorageNotes { get; private set; }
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

    public DateTimeOffset EffectiveExpiry => PickupDeadline < SafeUntil ? PickupDeadline : SafeUntil;

    public void UpdateDetails(
        Guid locationId,
        string foodName,
        string category,
        string dietType,
        string? description,
        decimal quantity,
        string unit,
        DateTimeOffset preparedAt,
        DateTimeOffset safeUntil,
        DateTimeOffset pickupStart,
        DateTimeOffset pickupDeadline,
        string? storageNotes,
        decimal reservedQuantity)
    {
        if (Status is DonationStatus.Completed or DonationStatus.Cancelled or DonationStatus.Expired or DonationStatus.Closed)
            throw new InvalidOperationException($"Cannot update a donation in '{Status}' status.");
        if (locationId == Guid.Empty)
            throw new ArgumentException("Location ID cannot be empty.", nameof(locationId));
        if (quantity < reservedQuantity)
            throw new InvalidOperationException($"Quantity cannot be reduced below already reserved quantity ({reservedQuantity}).");

        ValidateDetails(foodName, category, dietType, quantity, unit, safeUntil, pickupStart, pickupDeadline);

        LocationId = locationId;
        FoodName = foodName.Trim();
        Category = category.Trim();
        DietType = dietType.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        StorageNotes = string.IsNullOrWhiteSpace(storageNotes) ? null : storageNotes.Trim();
        Quantity = quantity;
        Unit = unit.Trim();
        PreparedAt = preparedAt;
        SafeUntil = safeUntil;
        PickupStart = pickupStart;
        PickupDeadline = pickupDeadline;

        if (Status is DonationStatus.Available or DonationStatus.PartiallyReserved or DonationStatus.FullyReserved)
            RecalculateAllocationStatus(reservedQuantity);
    }

    public void Publish(DateTimeOffset utcNow)
    {
        if (Status != DonationStatus.Draft)
            throw new InvalidOperationException("Only draft donations can be published.");
        if (utcNow >= EffectiveExpiry)
            throw new InvalidOperationException("Cannot publish a donation whose pickup or safety deadline has already passed.");

        Status = DonationStatus.Available;
    }

    public void Pause()
    {
        if (Status is not (DonationStatus.Available or DonationStatus.PartiallyReserved or DonationStatus.FullyReserved))
            throw new InvalidOperationException($"Cannot pause a donation in '{Status}' status.");

        Status = DonationStatus.Paused;
    }

    public void Resume(DateTimeOffset utcNow, decimal activeReservedQuantity)
    {
        if (Status != DonationStatus.Paused)
            throw new InvalidOperationException("Only paused donations can be resumed.");
        if (utcNow >= EffectiveExpiry)
            throw new InvalidOperationException("Cannot resume an expired donation.");

        RecalculateAllocationStatus(activeReservedQuantity);
    }

    public void Close()
    {
        if (Status is DonationStatus.Cancelled or DonationStatus.Expired or DonationStatus.Completed)
            throw new InvalidOperationException($"Cannot close a donation in '{Status}' status.");

        Status = DonationStatus.Closed;
    }

    public void Cancel()
    {
        if (Status is DonationStatus.Completed or DonationStatus.Expired or DonationStatus.Cancelled)
            throw new InvalidOperationException($"Cannot cancel a donation in '{Status}' status.");

        Status = DonationStatus.Cancelled;
    }

    public void MarkExpired()
    {
        if (Status is DonationStatus.Completed or DonationStatus.Cancelled or DonationStatus.Expired or DonationStatus.Closed)
            return;

        Status = DonationStatus.Expired;
    }

    public void MarkCompleted()
    {
        Status = DonationStatus.Completed;
    }

    public void RecalculateAllocationStatus(decimal activeReservedQuantity)
    {
        if (Status is DonationStatus.Paused or DonationStatus.Cancelled or DonationStatus.Expired or DonationStatus.Closed or DonationStatus.Completed)
            return;

        if (activeReservedQuantity <= 0)
            Status = DonationStatus.Available;
        else if (activeReservedQuantity < Quantity)
            Status = DonationStatus.PartiallyReserved;
        else
            Status = DonationStatus.FullyReserved;
    }

    private static void ValidateDetails(
        string foodName,
        string category,
        string dietType,
        decimal quantity,
        string unit,
        DateTimeOffset safeUntil,
        DateTimeOffset pickupStart,
        DateTimeOffset pickupDeadline)
    {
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
    }
}
