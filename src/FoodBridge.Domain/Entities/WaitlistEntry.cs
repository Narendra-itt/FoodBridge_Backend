using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a recipient organization's waitlist entry for a fully allocated donation.
/// </summary>
public class WaitlistEntry
{
    protected WaitlistEntry()
    {
    }

    public WaitlistEntry(
        Guid waitlistEntryId,
        Guid donationId,
        Guid recipientId,
        decimal requestedQuantity,
        int queuePosition,
        DateTimeOffset createdAt)
    {
        if (waitlistEntryId == Guid.Empty)
            throw new ArgumentException("Waitlist entry ID cannot be empty.", nameof(waitlistEntryId));
        if (donationId == Guid.Empty)
            throw new ArgumentException("Donation ID cannot be empty.", nameof(donationId));
        if (recipientId == Guid.Empty)
            throw new ArgumentException("Recipient ID cannot be empty.", nameof(recipientId));
        if (requestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedQuantity), "Requested quantity must be greater than zero.");
        if (queuePosition <= 0)
            throw new ArgumentOutOfRangeException(nameof(queuePosition), "Queue position must be positive.");

        WaitlistEntryId = waitlistEntryId;
        DonationId = donationId;
        RecipientId = recipientId;
        RequestedQuantity = requestedQuantity;
        QueuePosition = queuePosition;
        Status = WaitlistStatus.Waiting;
        CreatedAt = createdAt;
    }

    public Guid WaitlistEntryId { get; private set; }
    public Guid DonationId { get; private set; }
    public Guid RecipientId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public int QueuePosition { get; private set; }
    public DateTimeOffset? OfferExpiresAt { get; private set; }
    public WaitlistStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Donation Donation { get; private set; } = null!;
    public RecipientOrganization RecipientOrganization { get; private set; } = null!;

    public void MarkOffered(DateTimeOffset offerExpiresAt)
    {
        if (Status != WaitlistStatus.Waiting)
            return;

        Status = WaitlistStatus.Offered;
        OfferExpiresAt = offerExpiresAt;
    }

    public void MarkAccepted()
    {
        if (Status != WaitlistStatus.Offered)
            return;

        Status = WaitlistStatus.Accepted;
    }

    public void Cancel()
    {
        if (Status is WaitlistStatus.Expired or WaitlistStatus.Cancelled)
            return;

        Status = WaitlistStatus.Cancelled;
    }

    public void MarkExpired()
    {
        if (Status is WaitlistStatus.Expired or WaitlistStatus.Cancelled or WaitlistStatus.Accepted)
            return;

        Status = WaitlistStatus.Expired;
    }
}
