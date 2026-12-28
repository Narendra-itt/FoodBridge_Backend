using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Donors;

public sealed record LocationDto(
    Guid LocationId,
    string Address,
    decimal Latitude,
    decimal Longitude);

public sealed record CreateDonorProfileRequest(
    string BusinessName,
    string Address,
    decimal Latitude,
    decimal Longitude);

public sealed record UpdateDonorProfileRequest(
    string BusinessName,
    Guid? PrimaryLocationId,
    string? Address,
    decimal? Latitude,
    decimal? Longitude);

public sealed record DonorProfileDto(
    Guid DonorId,
    Guid UserId,
    string BusinessName,
    VerificationStatus VerificationStatus,
    string? RejectionReason,
    IReadOnlyList<LocationDto> PickupLocations);
