using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a recipient organization's appeal or review request for its reliability score.
/// </summary>
public class ReliabilityAppeal
{
    protected ReliabilityAppeal()
    {
        Reason = string.Empty;
    }

    public ReliabilityAppeal(
        Guid appealId,
        Guid recipientId,
        string reason,
        DateTimeOffset createdAt,
        Guid? requestId = null)
    {
        if (appealId == Guid.Empty)
            throw new ArgumentException("Appeal ID cannot be empty.", nameof(appealId));
        if (recipientId == Guid.Empty)
            throw new ArgumentException("Recipient ID cannot be empty.", nameof(recipientId));
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Appeal reason is required.", nameof(reason));

        AppealId = appealId;
        RecipientId = recipientId;
        RequestId = requestId;
        Reason = reason.Trim();
        Status = ReliabilityAppealStatus.Pending;
        CreatedAt = createdAt;
    }

    public Guid AppealId { get; private set; }
    public Guid RecipientId { get; private set; }
    public Guid? RequestId { get; private set; }
    public string Reason { get; private set; }
    public ReliabilityAppealStatus Status { get; private set; }
    public string? AdminNotes { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public decimal? AdjustedScore { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    public RecipientOrganization RecipientOrganization { get; private set; } = null!;

    public void Resolve(
        bool approve,
        Guid adminUserId,
        string adminNotes,
        DateTimeOffset reviewedAt,
        decimal? adjustedScore = null)
    {
        if (Status != ReliabilityAppealStatus.Pending)
            throw new InvalidOperationException("Only pending reliability appeals can be resolved.");
        if (adminUserId == Guid.Empty)
            throw new ArgumentException("Admin user ID cannot be empty.", nameof(adminUserId));
        if (string.IsNullOrWhiteSpace(adminNotes))
            throw new ArgumentException("Admin notes are required.", nameof(adminNotes));
        if (adjustedScore.HasValue && (adjustedScore.Value < 0m || adjustedScore.Value > 100m))
            throw new ArgumentOutOfRangeException(nameof(adjustedScore), "Adjusted score must be between 0 and 100.");

        Status = approve ? ReliabilityAppealStatus.Approved : ReliabilityAppealStatus.Rejected;
        ReviewedByUserId = adminUserId;
        AdminNotes = adminNotes.Trim();
        AdjustedScore = adjustedScore.HasValue ? Math.Round(adjustedScore.Value, 2, MidpointRounding.AwayFromZero) : null;
        ReviewedAt = reviewedAt;
    }
}
