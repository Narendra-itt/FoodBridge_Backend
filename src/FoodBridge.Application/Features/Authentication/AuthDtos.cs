using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Authentication;

public sealed record RegisterRequest(
    string Name,
    string Email,
    string Password,
    UserRole Role,
    string OrganizationOrBusinessName,
    int? Capacity = null,
    decimal? ServiceRadiusKm = null,
    string? CollectionCapability = null,
    string? Address = null,
    decimal? Latitude = null,
    decimal? Longitude = null);

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    UserRole Role,
    AccountStatus AccountStatus);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record RefreshTokenRequest(
    string RefreshToken);

public sealed record LogoutRequest(
    string? RefreshToken = null);

public sealed record AuthResponse(
    Guid UserId,
    string Name,
    string Email,
    UserRole Role,
    AccountStatus AccountStatus,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken);
