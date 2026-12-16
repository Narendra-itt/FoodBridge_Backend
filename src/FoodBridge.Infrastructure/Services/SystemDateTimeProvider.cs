using FoodBridge.Application.Interfaces;

namespace FoodBridge.Infrastructure.Services;

/// <summary>
/// System clock implementation returning UTC timestamps.
/// </summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
