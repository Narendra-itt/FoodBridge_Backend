using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Donations;

public sealed record CreateDonationRequest(
    Guid LocationId,
    string FoodName,
    string Category,
    string DietType,
    string? Description,
    decimal Quantity,
    string Unit,
    DateTimeOffset PreparedAt,
    DateTimeOffset PickupStart,
    DateTimeOffset PickupDeadline,
    string? StorageNotes,
    bool AcknowledgeDuplicate = false);

public sealed record UpdateDonationRequest(
    Guid LocationId,
    string FoodName,
    string Category,
    string DietType,
    string? Description,
    decimal Quantity,
    string Unit,
    DateTimeOffset PreparedAt,
    DateTimeOffset PickupStart,
    DateTimeOffset PickupDeadline,
    string? StorageNotes,
    bool AcknowledgeDuplicate = false);

public sealed record DonationDto(
    Guid DonationId,
    Guid DonorId,
    Guid LocationId,
    string FoodName,
    string Category,
    string DietType,
    string? Description,
    decimal Quantity,
    decimal ReservedQuantity,
    decimal RemainingQuantity,
    string Unit,
    DateTimeOffset PreparedAt,
    DateTimeOffset SafeUntil,
    DateTimeOffset PickupStart,
    DateTimeOffset PickupDeadline,
    string? StorageNotes,
    DonationStatus Status);

public sealed record NearbyDonationDto(
    Guid DonationId,
    string DonorBusinessName,
    string FoodName,
    string Category,
    string DietType,
    string? Description,
    decimal RemainingQuantity,
    string Unit,
    DateTimeOffset PickupStart,
    DateTimeOffset PickupDeadline,
    DateTimeOffset SafeUntil,
    string Address,
    decimal Latitude,
    decimal Longitude,
    double DistanceKm);

public sealed record NearbyRecipientDto(
    Guid RecipientId,
    string OrganizationName,
    int Capacity,
    decimal ServiceRadiusKm,
    string CollectionCapability,
    string Address,
    decimal Latitude,
    decimal Longitude,
    double DistanceKm,
    int ActiveRequestCount = 0);

public sealed record NearbyDonorDto(
    Guid DonorId,
    string BusinessName,
    string Address,
    decimal Latitude,
    decimal Longitude,
    double DistanceKm,
    int ActiveDonationCount,
    IReadOnlyList<NearbyDonationDto> ActiveDonations);

public sealed record NearbyDonationsQuery(
    decimal Latitude,
    decimal Longitude,
    double RadiusKm = 10,
    string? Category = null,
    string? DietType = null,
    decimal? MinQuantity = null,
    DateTimeOffset? MaxDeadline = null,
    string? SortBy = "distance");
