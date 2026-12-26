using FoodBridge.Domain.Entities;

namespace FoodBridge.Application.Interfaces;

/// <summary>
/// Dispatches persisted notifications in real time to connected user clients.
/// </summary>
public interface IRealTimeNotificationDispatcher
{
    Task DispatchAsync(Notification notification, CancellationToken cancellationToken = default);
}
