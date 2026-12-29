using FoodBridge.Application.Common;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Admin;

public interface IAdminService
{
    Task<PagedResult<PendingVerificationDto>> GetPendingVerificationsAsync(PagedRequest paging, CancellationToken cancellationToken = default);
    Task ApproveVerificationAsync(Guid adminUserId, Guid profileId, CancellationToken cancellationToken = default);
    Task RejectVerificationAsync(Guid adminUserId, Guid profileId, RejectVerificationRequest request, CancellationToken cancellationToken = default);
    Task<AccountStatusChangeDto> SuspendUserAsync(Guid adminUserId, Guid targetUserId, SuspendUserRequest? request = null, CancellationToken cancellationToken = default);
    Task<AccountStatusChangeDto> ReactivateUserAsync(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUserDto>> GetUsersAsync(UserRole? role, AccountStatus? status, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminDonationDto>> GetDonationsAsync(DonationStatus? status, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(string? entityType, Guid? actorUserId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FoodSafetyPolicyDto>> GetFoodSafetyPoliciesAsync(CancellationToken cancellationToken = default);
    Task<FoodSafetyPolicyDto> UpdateFoodSafetyPolicyAsync(Guid adminUserId, Guid policyId, UpdateFoodSafetyPolicyRequest request, CancellationToken cancellationToken = default);
}
