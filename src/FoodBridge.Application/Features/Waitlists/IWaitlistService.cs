using FoodBridge.Application.Common;

namespace FoodBridge.Application.Features.Waitlists;

public interface IWaitlistService
{
    Task<WaitlistEntryDto> JoinAsync(Guid userId, Guid donationId, JoinWaitlistRequest request, CancellationToken cancellationToken = default);
    Task LeaveAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<WaitlistEntryDto> GetMyEntryAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<PagedResult<WaitlistEntryDto>> GetForDonationAsync(Guid userId, Guid donationId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task NotifyNextEligibleAsync(Guid donationId, decimal releasedQuantity, CancellationToken cancellationToken = default);
}
