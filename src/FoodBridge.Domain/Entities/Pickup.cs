using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a pickup and handover record associated with an accepted donation request.
/// </summary>
public class Pickup
{
    protected Pickup()
    {
    }

    public Pickup(
        Guid pickupId,
        Guid requestId,
        PickupStatus pickupStatus = PickupStatus.Scheduled)
    {
        if (pickupId == Guid.Empty)
            throw new ArgumentException("Pickup ID cannot be empty.", nameof(pickupId));
        if (requestId == Guid.Empty)
            throw new ArgumentException("Request ID cannot be empty.", nameof(requestId));

        PickupId = pickupId;
        RequestId = requestId;
        PickupStatus = pickupStatus;
    }

    public Guid PickupId { get; private set; }
    public Guid RequestId { get; private set; }
    public PickupStatus PickupStatus { get; private set; }
    public DateTimeOffset? PickupAt { get; private set; }
    public DateTimeOffset? HandoverAt { get; private set; }
    public DateTimeOffset? NoShowAt { get; private set; }
    public string? EvidenceReference { get; private set; }
    public string? DiscrepancyNotes { get; private set; }

    public DonationRequest DonationRequest { get; private set; } = null!;

    public void MarkHandedOver(DateTimeOffset handoverAt, string? evidenceReference = null)
    {
        PickupStatus = PickupStatus.HandedOver;
        PickupAt ??= handoverAt;
        HandoverAt = handoverAt;
        if (!string.IsNullOrWhiteSpace(evidenceReference))
            EvidenceReference = evidenceReference.Trim();
    }

    public void MarkNoShow(DateTimeOffset noShowAt, string? notes = null)
    {
        PickupStatus = PickupStatus.NoShow;
        NoShowAt = noShowAt;
        if (!string.IsNullOrWhiteSpace(notes))
            DiscrepancyNotes = notes.Trim();
    }

    public void MarkDisputed(DateTimeOffset reportedAt, string? notes)
    {
        PickupStatus = PickupStatus.Disputed;
        PickupAt ??= reportedAt;
        DiscrepancyNotes = string.IsNullOrWhiteSpace(notes) ? DiscrepancyNotes : notes.Trim();
    }

    public void MarkCancelled()
    {
        PickupStatus = PickupStatus.Cancelled;
    }
}
