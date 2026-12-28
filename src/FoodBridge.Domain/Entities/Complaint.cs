using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a complaint or operational incident raised by a donor or recipient for a donation request.
/// </summary>
public class Complaint
{
    protected Complaint()
    {
        Category = string.Empty;
        Description = string.Empty;
    }

    public Complaint(
        Guid complaintId,
        Guid requestId,
        Guid raisedByUserId,
        string category,
        string description,
        DateTimeOffset createdAt)
    {
        if (complaintId == Guid.Empty)
            throw new ArgumentException("Complaint ID cannot be empty.", nameof(complaintId));
        if (requestId == Guid.Empty)
            throw new ArgumentException("Request ID cannot be empty.", nameof(requestId));
        if (raisedByUserId == Guid.Empty)
            throw new ArgumentException("RaisedByUserId cannot be empty.", nameof(raisedByUserId));
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));

        ComplaintId = complaintId;
        RequestId = requestId;
        RaisedByUserId = raisedByUserId;
        Category = category.Trim();
        Description = description.Trim();
        Status = ComplaintStatus.Open;
        CreatedAt = createdAt;
    }

    public Guid ComplaintId { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid RaisedByUserId { get; private set; }
    public string Category { get; private set; }
    public string Description { get; private set; }
    public ComplaintStatus Status { get; private set; }
    public string? Resolution { get; private set; }
    public Guid? ResolvedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    public DonationRequest Request { get; private set; } = null!;
    public User RaisedByUser { get; private set; } = null!;

    public void MarkUnderReview()
    {
        if (Status == ComplaintStatus.Open)
            Status = ComplaintStatus.UnderReview;
    }

    public void Resolve(Guid adminUserId, string resolution, DateTimeOffset utcNow, bool dismiss = false)
    {
        if (adminUserId == Guid.Empty)
            throw new ArgumentException("Admin user ID cannot be empty.", nameof(adminUserId));
        if (string.IsNullOrWhiteSpace(resolution))
            throw new ArgumentException("Resolution notes are required.", nameof(resolution));
        if (Status is ComplaintStatus.Resolved or ComplaintStatus.Dismissed)
            throw new InvalidOperationException("Complaint is already closed.");

        Status = dismiss ? ComplaintStatus.Dismissed : ComplaintStatus.Resolved;
        Resolution = resolution.Trim();
        ResolvedByUserId = adminUserId;
        ResolvedAt = utcNow;
    }
}
