using FoodBridge.Application.Common;

namespace FoodBridge.Application.Features.Admin;

public interface IAdminService
{
    Task<PagedResult<PendingVerificationDto>> GetPendingVerificationsAsync(PagedRequest paging, CancellationToken cancellationToken = default);
    Task ApproveVerificationAsync(Guid adminUserId, Guid profileId, CancellationToken cancellationToken = default);
    Task RejectVerificationAsync(Guid adminUserId, Guid profileId, RejectVerificationRequest request, CancellationToken cancellationToken = default);
    Task<AccountStatusChangeDto> SuspendUserAsync(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<AccountStatusChangeDto> ReactivateUserAsync(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default);
}
