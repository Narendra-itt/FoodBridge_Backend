using FoodBridge.Application.Common;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Matching;

public interface IMatchingService
{
    Task<PagedResult<MatchedRecipientDto>> GetMatchedRecipientsForDonationAsync(
        Guid userId,
        UserRole role,
        Guid donationId,
        PagedRequest paging,
        CancellationToken cancellationToken = default);

    Task<PagedResult<MatchedDonationDto>> GetMatchedDonationsForRecipientAsync(
        Guid userId,
        UserRole role,
        Guid recipientId,
        PagedRequest paging,
        CancellationToken cancellationToken = default);

    Task<PagedResult<MatchingRecommendationDto>> GetRecommendationsAsync(
        Guid userId,
        UserRole role,
        PagedRequest paging,
        CancellationToken cancellationToken = default);
}
