namespace FoodBridge.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        Guid? actorUserId,
        string entityType,
        Guid entityId,
        string action,
        object? beforeState,
        object? afterState,
        CancellationToken cancellationToken = default);
}
