using FoodBridge.Application.Features.Donors;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Recipients;

public sealed record CreateRecipientProfileRequest(
    string OrganizationName,
    int Capacity,
    decimal ServiceRadiusKm,
    string CollectionCapability,
    string Address,
    decimal Latitude,
    decimal Longitude);

public sealed record UpdateRecipientProfileRequest(
    string OrganizationName,
    int Capacity,
    decimal ServiceRadiusKm,
    string CollectionCapability,
    Guid? PrimaryLocationId,
    string? Address,
    decimal? Latitude,
    decimal? Longitude);

public sealed record RecipientProfileDto(
    Guid RecipientId,
    Guid UserId,
    string OrganizationName,
    int Capacity,
    decimal ServiceRadiusKm,
    string CollectionCapability,
    VerificationStatus VerificationStatus,
    string? RejectionReason,
    IReadOnlyList<LocationDto> ServiceLocations);
