namespace FoodBridge.Application.Features.Analytics;

public interface IAnalyticsService
{
    Task<DonorAnalyticsDto> GetDonorAnalyticsAsync(Guid userId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default);
    Task<RecipientAnalyticsDto> GetRecipientAnalyticsAsync(Guid userId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default);
    Task<AdminAnalyticsDto> GetAdminAnalyticsAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default);
}
