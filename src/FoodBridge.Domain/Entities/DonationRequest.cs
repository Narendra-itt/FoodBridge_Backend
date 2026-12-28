using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a recipient organization's request for a quantity of a food donation.
/// </summary>
public class DonationRequest
{
    private readonly List<Pickup> _pickups = [];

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
    public string? DecisionReason { get; private set; }
    public decimal? DonorReportedQuantity { get; private set; }
    public decimal? RecipientReportedQuantity { get; private set; }
    public DateTimeOffset? DonorConfirmedAt { get; private set; }
    public DateTimeOffset? RecipientConfirmedAt { get; private set; }
    public bool RequiresRecipientConfirmation { get; private set; }

    public Donation Donation { get; private set; } = null!;
    public RecipientOrganization RecipientOrganization { get; private set; } = null!;
    public IReadOnlyCollection<Pickup> Pickups => _pickups.AsReadOnly();

    public bool IsActiveReservation =>
        Status is DonationRequestStatus.Accepted
            or DonationRequestStatus.PartiallyAccepted
            or DonationRequestStatus.AwaitingPickup;

    public void Accept(decimal approvedQuantity)
    {
        if (Status != DonationRequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be accepted.");
        if (approvedQuantity <= 0 || approvedQuantity > RequestedQuantity)
            throw new ArgumentOutOfRangeException(nameof(approvedQuantity), "Approved quantity must be positive and not exceed requested quantity.");

        ApprovedQuantity = approvedQuantity;
        Status = approvedQuantity < RequestedQuantity
            ? DonationRequestStatus.PartiallyAccepted
            : DonationRequestStatus.Accepted;
    }

    public void AdjustApprovedQuantity(decimal adjustedQuantity)
    {
        if (Status is not (DonationRequestStatus.Pending or DonationRequestStatus.Accepted or DonationRequestStatus.PartiallyAccepted))
            throw new InvalidOperationException($"Cannot adjust a request in '{Status}' status.");
        if (adjustedQuantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(adjustedQuantity), "Adjusted quantity must be greater than zero.");

        ApprovedQuantity = adjustedQuantity;
        RequiresRecipientConfirmation = true;
        Status = adjustedQuantity < RequestedQuantity
            ? DonationRequestStatus.PartiallyAccepted
            : DonationRequestStatus.Accepted;
    }

    public void ConfirmAdjustment()
    {
        if (!IsActiveReservation || !RequiresRecipientConfirmation)
            throw new InvalidOperationException("No pending quantity adjustment requires confirmation.");

        RequiresRecipientConfirmation = false;
    }

    public void Decline(string? reason = null)
    {
        if (Status != DonationRequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be declined.");

        Status = DonationRequestStatus.Declined;
        DecisionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    public void Cancel()
    {
        if (Status is DonationRequestStatus.Completed or DonationRequestStatus.Cancelled or DonationRequestStatus.Expired or DonationRequestStatus.Declined)
            throw new InvalidOperationException($"Cannot cancel a request in '{Status}' status.");

        Status = DonationRequestStatus.Cancelled;
    }

    public void MarkExpired()
    {
        if (Status is DonationRequestStatus.Completed or DonationRequestStatus.Cancelled or DonationRequestStatus.Expired or DonationRequestStatus.Declined)
            return;

        Status = DonationRequestStatus.Expired;
    }

    public void MarkNoShow()
    {
        if (!IsActiveReservation)
            throw new InvalidOperationException("Only accepted/awaiting-pickup requests can be marked No-Show.");

        Status = DonationRequestStatus.NoShow;
    }

    public void RecordDonorConfirmation(decimal handedOverQuantity, DateTimeOffset confirmedAt)
    {
        if (!IsActiveReservation)
            throw new InvalidOperationException("Request is not in an active pickup state.");
        if (handedOverQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(handedOverQuantity), "Quantity cannot be negative.");

        DonorReportedQuantity = handedOverQuantity;
        DonorConfirmedAt = confirmedAt;
        EvaluateHandoverCompletion();
    }

    public void RecordRecipientConfirmation(decimal receivedQuantity, DateTimeOffset confirmedAt)
    {
        if (!IsActiveReservation)
            throw new InvalidOperationException("Request is not in an active pickup state.");
        if (receivedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(receivedQuantity), "Quantity cannot be negative.");

        RecipientReportedQuantity = receivedQuantity;
        RecipientConfirmedAt = confirmedAt;
        EvaluateHandoverCompletion();
    }

    public void RecordDiscrepancy(decimal? donorQuantity, decimal? recipientQuantity, string? reason)
    {
        if (Status is DonationRequestStatus.Completed or DonationRequestStatus.Cancelled or DonationRequestStatus.Expired)
            throw new InvalidOperationException($"Cannot report discrepancy for a request in '{Status}' status.");

        if (donorQuantity.HasValue) DonorReportedQuantity = donorQuantity.Value;
        if (recipientQuantity.HasValue) RecipientReportedQuantity = recipientQuantity.Value;
        DecisionReason = string.IsNullOrWhiteSpace(reason) ? DecisionReason : reason.Trim();
        Status = DonationRequestStatus.Disputed;
    }

    private void EvaluateHandoverCompletion()
    {
        if (!DonorReportedQuantity.HasValue || !RecipientReportedQuantity.HasValue)
        {
            Status = DonationRequestStatus.AwaitingPickup;
            return;
        }

        if (DonorReportedQuantity.Value == RecipientReportedQuantity.Value)
        {
            ActualQuantity = DonorReportedQuantity.Value;
            Status = DonationRequestStatus.Completed;
        }
        else
        {
            Status = DonationRequestStatus.Disputed;
        }
    }
}
