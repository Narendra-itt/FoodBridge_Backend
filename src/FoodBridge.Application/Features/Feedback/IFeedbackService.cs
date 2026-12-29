namespace FoodBridge.Application.Features.Feedback;

public interface IFeedbackService
{
    Task<FeedbackDto> SubmitAsync(Guid userId, Guid requestId, SubmitFeedbackRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeedbackDto>> GetForRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
}
