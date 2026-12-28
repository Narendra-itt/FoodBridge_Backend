using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Users;

public sealed record UserProfileDto(
    Guid UserId,
    string Name,
    string Email,
    UserRole Role,
    AccountStatus AccountStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateUserProfileRequest(string Name);
