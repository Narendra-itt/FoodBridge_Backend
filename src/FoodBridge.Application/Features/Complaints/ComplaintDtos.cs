using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Complaints;

public sealed record CreateComplaintRequest(
    Guid RequestId,
    string Category,
    string Description);

public sealed record ResolveComplaintRequest(
    string Resolution,
    bool Dismiss = false);

public sealed record ComplaintDto(
    Guid ComplaintId,
    Guid RequestId,
    Guid RaisedByUserId,
    string RaisedByName,
    string Category,
    string Description,
    ComplaintStatus Status,
    string? Resolution,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt);
