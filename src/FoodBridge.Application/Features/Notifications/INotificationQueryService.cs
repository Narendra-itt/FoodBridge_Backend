using FoodBridge.Application.Common;

namespace FoodBridge.Application.Features.Notifications;

public interface INotificationQueryService
{
    Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(Guid userId, PagedRequest paging, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
}
