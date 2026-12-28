namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a post-pickup rating and optional comment submitted by either party for a completed request.
/// </summary>
public class Feedback
{
    protected Feedback()
    {
    }

    public Feedback(
        Guid feedbackId,
        Guid requestId,
        Guid reviewerUserId,
        Guid revieweeUserId,
        int rating,
        string? comment,
        DateTimeOffset createdAt)
    {
        if (feedbackId == Guid.Empty)
            throw new ArgumentException("Feedback ID cannot be empty.", nameof(feedbackId));
        if (requestId == Guid.Empty)
            throw new ArgumentException("Request ID cannot be empty.", nameof(requestId));
        if (reviewerUserId == Guid.Empty)
            throw new ArgumentException("Reviewer user ID cannot be empty.", nameof(reviewerUserId));
        if (revieweeUserId == Guid.Empty)
            throw new ArgumentException("Reviewee user ID cannot be empty.", nameof(revieweeUserId));
        if (rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");

        FeedbackId = feedbackId;
        RequestId = requestId;
        ReviewerUserId = reviewerUserId;
        RevieweeUserId = revieweeUserId;
        Rating = rating;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        CreatedAt = createdAt;
    }

    public Guid FeedbackId { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid ReviewerUserId { get; private set; }
    public Guid RevieweeUserId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public DonationRequest Request { get; private set; } = null!;
    public User ReviewerUser { get; private set; } = null!;
    public User RevieweeUser { get; private set; } = null!;
}
