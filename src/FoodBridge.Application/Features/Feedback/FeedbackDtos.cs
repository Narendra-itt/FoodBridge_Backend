namespace FoodBridge.Application.Features.Feedback;

public sealed record SubmitFeedbackRequest(
    int Rating,
    string? Comment);

public sealed record FeedbackDto(
    Guid FeedbackId,
    Guid RequestId,
    Guid ReviewerUserId,
    string ReviewerName,
    Guid RevieweeUserId,
    int Rating,
    string? Comment,
    DateTimeOffset CreatedAt);
