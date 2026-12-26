using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Notifications;

public sealed record NotificationDto(
    Guid NotificationId,
    NotificationChannel Channel,
    NotificationType Type,
    string Message,
    bool IsRead,
    NotificationDeliveryStatus DeliveryStatus,
    DateTimeOffset CreatedAt);
