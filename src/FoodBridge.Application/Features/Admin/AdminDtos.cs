using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Admin;

public sealed record PendingVerificationDto(
    Guid ProfileId,
    Guid UserId,
    UserRole Role,
    string OrganizationOrBusinessName,
    VerificationStatus VerificationStatus);

public sealed record RejectVerificationRequest(string Reason);

public sealed record SuspendUserRequest(
    bool CancelActiveListings = false,
    string? Reason = null);

public sealed record AccountStatusChangeDto(
    Guid UserId,
    AccountStatus AccountStatus);

public sealed record AdminUserDto(
    Guid UserId,
    string Name,
    string Email,
    UserRole Role,
    AccountStatus AccountStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record AdminDonationDto(
    Guid DonationId,
    Guid DonorId,
    string DonorBusinessName,
    string FoodName,
    string Category,
    string DietType,
    decimal Quantity,
    string Unit,
    DonationStatus Status,
    DateTimeOffset PickupDeadline,
    DateTimeOffset SafeUntil);

public sealed record AuditLogDto(
    Guid AuditLogId,
    Guid? ActorUserId,
    string EntityType,
    Guid EntityId,
    string Action,
    string? BeforeJson,
    string? AfterJson,
    DateTimeOffset CreatedAt);

public sealed record FoodSafetyPolicyDto(
    Guid PolicyId,
    string FoodCategory,
    int MaxHoldingHours,
    DateTimeOffset EffectiveFrom,
    bool IsActive);

public sealed record UpdateFoodSafetyPolicyRequest(
    int MaxHoldingHours,
    bool IsActive);
