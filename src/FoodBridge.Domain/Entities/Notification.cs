using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a platform notification delivered to a user across a configured channel.
/// </summary>
public class Notification
{
    protected Notification()
    {
        Message = string.Empty;
    }

    public Notification(
        Guid notificationId,
        Guid userId,
        NotificationChannel channel,
        NotificationType type,
        string message,
        DateTimeOffset createdAt,
        NotificationDeliveryStatus deliveryStatus = NotificationDeliveryStatus.Sent)
    {
        if (notificationId == Guid.Empty)
            throw new ArgumentException("Notification ID cannot be empty.", nameof(notificationId));
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Notification message is required.", nameof(message));

        NotificationId = notificationId;
        UserId = userId;
        Channel = channel;
        Type = type;
        Message = message.Trim();
        IsRead = false;
        DeliveryStatus = deliveryStatus;
        CreatedAt = createdAt;
    }

    public Guid NotificationId { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public NotificationType Type { get; private set; }
    public string Message { get; private set; }
    public bool IsRead { get; private set; }
    public NotificationDeliveryStatus DeliveryStatus { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User User { get; private set; } = null!;

    public void MarkAsRead()
    {
        IsRead = true;
    }
}
