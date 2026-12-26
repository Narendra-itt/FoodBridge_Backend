using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Interfaces;

public sealed record NotificationMessage(
    Guid UserId,
    NotificationType Type,
    string Message,
    NotificationChannel Channel = NotificationChannel.InApp);

public interface INotificationService
{
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
