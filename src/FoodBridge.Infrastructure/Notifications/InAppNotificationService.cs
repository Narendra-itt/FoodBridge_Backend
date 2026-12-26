using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Infrastructure.Notifications;

public sealed class InAppNotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealTimeNotificationDispatcher? _realTimeDispatcher;

    public InAppNotificationService(
        INotificationRepository notificationRepository,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IRealTimeNotificationDispatcher? realTimeDispatcher = null)
    {
        _notificationRepository = notificationRepository;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _realTimeDispatcher = realTimeDispatcher;
    }

    public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var notification = new Notification(
            Guid.NewGuid(),
            message.UserId,
            NotificationChannel.InApp,
            message.Type,
            message.Message,
            _dateTimeProvider.UtcNow,
            NotificationDeliveryStatus.Sent);

        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_realTimeDispatcher is not null)
        {
            await _realTimeDispatcher.DispatchAsync(notification, cancellationToken);
        }
    }
}
