using FoodBridge.Application.Common;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Reliability;

public interface IReliabilityScoreService
{
    Task<decimal> RecalculateAsync(Guid recipientId, CancellationToken cancellationToken = default);
    Task<ReliabilityBreakdownDto> GetMyReliabilityAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ReliabilityBreakdownDto> GetRecipientReliabilityAsync(Guid recipientId, CancellationToken cancellationToken = default);
    Task<ReliabilityAppealDto> SubmitAppealAsync(Guid userId, SubmitReliabilityAppealRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ReliabilityAppealDto>> GetAppealsAsync(ReliabilityAppealStatus? status, PagedRequest paging, CancellationToken cancellationToken = default);
    Task<ReliabilityBreakdownDto> OverrideScoreAsync(Guid adminUserId, Guid recipientId, AdminReliabilityOverrideRequest request, CancellationToken cancellationToken = default);
    Task<ReliabilityAppealDto> ResolveAppealAsync(Guid adminUserId, Guid appealId, ResolveReliabilityAppealRequest request, CancellationToken cancellationToken = default);
}
