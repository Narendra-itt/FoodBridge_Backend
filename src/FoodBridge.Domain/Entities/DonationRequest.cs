using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a recipient organization's request for a quantity of a food donation.
/// </summary>
public class DonationRequest
{
    protected DonationRequest()
    {
    }

    public DonationRequest(
        Guid requestId,
        Guid donationId,
        Guid recipientId,
        decimal requestedQuantity,
        DateTimeOffset? expectedArrivalAt,
        DateTimeOffset createdAt,
        DonationRequestStatus status = DonationRequestStatus.Pending)
    {
        if (requestId == Guid.Empty)
            throw new ArgumentException("Request ID cannot be empty.", nameof(requestId));
        if (donationId == Guid.Empty)
            throw new ArgumentException("Donation ID cannot be empty.", nameof(donationId));
        if (recipientId == Guid.Empty)
            throw new ArgumentException("Recipient ID cannot be empty.", nameof(recipientId));
        if (requestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestedQuantity), "Requested quantity must be greater than zero.");

        RequestId = requestId;
        DonationId = donationId;
        RecipientId = recipientId;
        RequestedQuantity = requestedQuantity;
        ExpectedArrivalAt = expectedArrivalAt;
        CreatedAt = createdAt;
        Status = status;
    }

    public Guid RequestId { get; private set; }
    public Guid DonationId { get; private set; }
    public Guid RecipientId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public decimal? ApprovedQuantity { get; private set; }
    public decimal? ActualQuantity { get; private set; }
    public DonationRequestStatus Status { get; private set; }
    public DateTimeOffset? ExpectedArrivalAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Donation Donation { get; private set; } = null!;
    public RecipientOrganization RecipientOrganization { get; private set; } = null!;
}
