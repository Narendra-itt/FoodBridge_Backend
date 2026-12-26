namespace FoodBridge.Application.Features.Users;

public interface IUserService
{
    Task<UserProfileDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateCurrentUserAsync(Guid userId, UpdateUserProfileRequest request, CancellationToken cancellationToken = default);
}
