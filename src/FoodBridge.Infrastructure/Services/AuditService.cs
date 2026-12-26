using System.Text.Json;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;

namespace FoodBridge.Infrastructure.Services;

public sealed class AuditService : IAuditService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuditService(
        IAuditLogRepository auditLogRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _auditLogRepository = auditLogRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task LogAsync(
        Guid? actorUserId,
        string entityType,
        Guid entityId,
        string action,
        object? beforeState,
        object? afterState,
        CancellationToken cancellationToken = default)
    {
        var beforeJson = beforeState is null ? null : JsonSerializer.Serialize(beforeState);
        var afterJson = afterState is null ? null : JsonSerializer.Serialize(afterState);

        var entry = new AuditLog(
            Guid.NewGuid(),
            actorUserId,
            entityType,
            entityId,
            action,
            beforeJson,
            afterJson,
            _dateTimeProvider.UtcNow);

        await _auditLogRepository.AddAsync(entry, cancellationToken);
    }
}
