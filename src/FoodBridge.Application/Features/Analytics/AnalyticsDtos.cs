namespace FoodBridge.Application.Features.Analytics;

public sealed record CategoryBreakdownDto(string Category, int Count, decimal TotalQuantity);

public sealed record MonthlyTrendDto(int Year, int Month, int CompletedCount, decimal RescuedQuantity);

public sealed record TopParticipantDto(Guid Id, string Name, int CompletedCount, decimal TotalQuantity);

public sealed record EstimatedImpactDto(
    decimal EstimatedMealsSupported,
    decimal EstimatedCo2PreventedKg,
    string MethodologyNote,
    bool IsEstimated = true);

public sealed record DonorAnalyticsDto(
    int TotalDonations,
    int CompletedDonations,
    int ExpiredDonations,
    decimal TotalQuantityDonated,
    decimal TotalQuantityRescued,
    double CompletionRatePercent,
    double AveragePickupMinutes,
    IReadOnlyList<CategoryBreakdownDto> Categories,
    IReadOnlyList<MonthlyTrendDto> MonthlyTrends,
    EstimatedImpactDto EstimatedImpact);

public sealed record RecipientAnalyticsDto(
    int TotalRequests,
    int AcceptedOrCompletedRequests,
    int SuccessfulCollections,
    decimal TotalQuantityReceived,
    double AcceptanceRatePercent,
    double AverageCollectionMinutes,
    IReadOnlyList<CategoryBreakdownDto> Categories,
    IReadOnlyList<MonthlyTrendDto> MonthlyTrends,
    EstimatedImpactDto EstimatedImpact);

public sealed record AdminAnalyticsDto(
    int TotalRegisteredDonors,
    int TotalRegisteredRecipients,
    int TotalActiveDonations,
    int TotalCompletedDonations,
    int TotalExpiredDonations,
    decimal TotalActualFoodRescued,
    IReadOnlyList<CategoryBreakdownDto> Categories,
    IReadOnlyList<MonthlyTrendDto> MonthlyTrends,
    IReadOnlyList<TopParticipantDto> TopDonors,
    IReadOnlyList<TopParticipantDto> TopRecipients,
    EstimatedImpactDto EstimatedImpact);

public sealed class ImpactEstimationOptions
{
    public const string SectionName = "ImpactEstimation";

    public decimal MealsPerUnit { get; set; } = 1.0m;
    public decimal Co2KgPerUnit { get; set; } = 2.5m;
}
