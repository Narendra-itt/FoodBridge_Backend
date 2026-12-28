using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Reliability;

public sealed record ReliabilityBreakdownDto(
    Guid RecipientId,
    string OrganizationName,
    decimal? CurrentScore,
    decimal ComputedScore,
    int RollingWindowDays,
    int CompletedPickups,
    int RecipientCancellations,
    int ConfirmedNoShows,
    int UnresolvedIncidents,
    string Explanation,
    IReadOnlyList<ReliabilityAppealDto> Appeals);

public sealed record ReliabilityAppealDto(
    Guid AppealId,
    Guid RecipientId,
    string OrganizationName,
    Guid? RequestId,
    string Reason,
    ReliabilityAppealStatus Status,
    string? AdminNotes,
    decimal? AdjustedScore,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

public sealed record SubmitReliabilityAppealRequest(
    string Reason,
    Guid? RequestId = null);

public sealed record AdminReliabilityOverrideRequest(
    decimal NewScore,
    string Reason);

public sealed record ResolveReliabilityAppealRequest(
    bool Approve,
    string AdminNotes,
    decimal? AdjustedScore = null);
