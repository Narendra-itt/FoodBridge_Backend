using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;

namespace FoodBridge.Application.Features.Notifications;

public sealed class NotificationQueryService : INotificationQueryService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationQueryService(
        INotificationRepository notificationRepository,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        Guid userId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var skip = (page - 1) * size;

        var notifications = await _notificationRepository.GetByUserIdAsync(userId, skip, size, cancellationToken);
        var total = await _notificationRepository.CountByUserIdAsync(userId, cancellationToken);

        var items = notifications.Select(n => new NotificationDto(
            n.NotificationId,
            n.Channel,
            n.Type,
            n.Message,
            n.IsRead,
            n.DeliveryStatus,
            n.CreatedAt)).ToList();

        return new PagedResult<NotificationDto>(items, total, page, size);
    }

    public async Task MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.GetByIdAsync(notificationId, cancellationToken)
            ?? throw new NotFoundException("Notification", notificationId);

        if (notification.UserId != userId)
            throw new ForbiddenException("You cannot access another user's notification.");

        notification.MarkAsRead();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
