using FoodBridge.Application.Common;

namespace FoodBridge.Application.Features.DonationRequests;

public interface IDonationRequestService
{
    Task<DonationRequestDto> SubmitAsync(Guid userId, Guid donationId, SubmitDonationRequestDto request, CancellationToken cancellationToken = default);
    Task<PagedResult<DonationRequestDto>> GetMyRequestsAsync(Guid userId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<DonationRequestDto>> GetRequestsForDonationAsync(Guid userId, Guid donationId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<DonationRequestDto> AcceptAsync(Guid userId, Guid requestId, AcceptDonationRequestDto? request, CancellationToken cancellationToken = default);
    Task<DonationRequestDto> AdjustAsync(Guid userId, Guid requestId, AdjustDonationRequestDto request, CancellationToken cancellationToken = default);
    Task<DonationRequestDto> ConfirmAdjustmentAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
    Task<DonationRequestDto> DeclineAsync(Guid userId, Guid requestId, DeclineDonationRequestDto? request, CancellationToken cancellationToken = default);
    Task<DonationRequestDto> CancelAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
}
