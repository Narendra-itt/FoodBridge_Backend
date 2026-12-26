namespace FoodBridge.Application.Features.Matching;

public sealed record MatchedRecipientDto(
    Guid RecipientId,
    string OrganizationName,
    int Capacity,
    decimal ServiceRadiusKm,
    string CollectionCapability,
    double DistanceKm,
    int MatchScore,
    bool QuantityCompatible,
    bool AvailabilityCompatible,
    IReadOnlyList<string> Explanations,
    IReadOnlyList<string> Warnings);

public sealed record MatchedDonationDto(
    Guid DonationId,
    string DonorBusinessName,
    string FoodName,
    string Category,
    string DietType,
    decimal RemainingQuantity,
    string Unit,
    DateTimeOffset PickupDeadline,
    DateTimeOffset SafeUntil,
    string Address,
    double DistanceKm,
    int MatchScore,
    bool QuantityCompatible,
    bool AvailabilityCompatible,
    IReadOnlyList<string> Explanations,
    IReadOnlyList<string> Warnings);

public sealed record MatchingRecommendationDto(
    string TargetType,
    Guid TargetId,
    string Title,
    int MatchScore,
    double DistanceKm,
    bool QuantityCompatible,
    bool AvailabilityCompatible,
    IReadOnlyList<string> Explanations,
    IReadOnlyList<string> Warnings);
