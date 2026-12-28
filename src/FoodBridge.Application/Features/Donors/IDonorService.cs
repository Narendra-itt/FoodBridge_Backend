namespace FoodBridge.Application.Features.Donors;

public interface IDonorService
{
    Task<DonorProfileDto> CreateProfileAsync(Guid userId, CreateDonorProfileRequest request, CancellationToken cancellationToken = default);
    Task<DonorProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<DonorProfileDto> UpdateMyProfileAsync(Guid userId, UpdateDonorProfileRequest request, CancellationToken cancellationToken = default);
}
