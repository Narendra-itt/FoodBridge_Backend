using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Admin;

public sealed record PendingVerificationDto(
    Guid ProfileId,
    Guid UserId,
    UserRole Role,
    string OrganizationOrBusinessName,
    VerificationStatus VerificationStatus);

public sealed record RejectVerificationRequest(string Reason);

public sealed record AccountStatusChangeDto(
    Guid UserId,
    AccountStatus AccountStatus);
