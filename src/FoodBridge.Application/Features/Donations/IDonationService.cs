using FoodBridge.Application.Common;

namespace FoodBridge.Application.Features.Donations;

public interface IDonationService
{
    Task<DonationDto> CreateAsync(Guid userId, CreateDonationRequest request, CancellationToken cancellationToken = default);
    Task<DonationDto> UpdateAsync(Guid userId, Guid donationId, UpdateDonationRequest request, CancellationToken cancellationToken = default);
    Task<DonationDto> GetByIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<PagedResult<DonationDto>> GetMineAsync(Guid userId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<DonationDto> PublishAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<DonationDto> PauseAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<DonationDto> ResumeAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<DonationDto> CloseAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<DonationDto> CancelAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task DeleteDraftAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default);
    Task<PagedResult<NearbyDonationDto>> GetNearbyDonationsAsync(NearbyDonationsQuery query, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<NearbyDonorDto>> GetNearbyDonorsAsync(decimal latitude, decimal longitude, double radiusKm, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<PagedResult<NearbyRecipientDto>> GetNearbyRecipientsAsync(Guid userId, Guid? donationId, decimal? latitude, decimal? longitude, double? radiusKm, PagedRequest paging, CancellationToken cancellationToken = default);
}
