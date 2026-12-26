using FoodBridge.Application.Features.Notifications;
using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Entities;
using Microsoft.AspNetCore.SignalR;

namespace FoodBridge.API.Hubs;

public sealed class SignalRNotificationDispatcher : IRealTimeNotificationDispatcher
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<SignalRNotificationDispatcher> _logger;

    public SignalRNotificationDispatcher(
        IHubContext<NotificationHub> hubContext,
        ILogger<SignalRNotificationDispatcher> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task DispatchAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new NotificationDto(
                notification.NotificationId,
                notification.Channel,
                notification.Type,
                notification.Message,
                notification.IsRead,
                notification.DeliveryStatus,
                notification.CreatedAt);

            await _hubContext.Clients
                .Group(notification.UserId.ToString())
                .SendAsync("ReceiveNotification", payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Real-time notification dispatch failed for UserId {UserId}.", notification.UserId);
        }
    }
}
