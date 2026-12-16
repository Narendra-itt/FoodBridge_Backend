namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents an append-only audit trail entry recording critical state changes and administrative actions.
/// </summary>
public class AuditLog
{
    protected AuditLog()
    {
        EntityType = string.Empty;
        Action = string.Empty;
    }

    public AuditLog(
        Guid auditLogId,
        Guid? actorUserId,
        string entityType,
        Guid entityId,
        string action,
        string? beforeJson,
        string? afterJson,
        DateTimeOffset createdAt)
    {
        if (auditLogId == Guid.Empty)
            throw new ArgumentException("Audit log ID cannot be empty.", nameof(auditLogId));
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required.", nameof(entityType));
        if (entityId == Guid.Empty)
            throw new ArgumentException("Entity ID cannot be empty.", nameof(entityId));
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Action is required.", nameof(action));

        AuditLogId = auditLogId;
        ActorUserId = actorUserId;
        EntityType = entityType.Trim();
        EntityId = entityId;
        Action = action.Trim();
        BeforeJson = beforeJson;
        AfterJson = afterJson;
        CreatedAt = createdAt;
    }

    public Guid AuditLogId { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public string EntityType { get; private set; }
    public Guid EntityId { get; private set; }
    public string Action { get; private set; }
    public string? BeforeJson { get; private set; }
    public string? AfterJson { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User? ActorUser { get; private set; }
}
