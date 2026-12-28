using FoodBridge.Application.Common;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Complaints;

public interface IComplaintService
{
    Task<ComplaintDto> SubmitAsync(Guid userId, CreateComplaintRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ComplaintDto>> GetMineAsync(Guid userId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<ComplaintDto>> GetAllForAdminAsync(ComplaintStatus? status, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<ComplaintDto> ResolveAsync(Guid adminUserId, Guid complaintId, ResolveComplaintRequest request, CancellationToken cancellationToken = default);
}
