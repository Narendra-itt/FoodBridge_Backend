namespace FoodBridge.Application.Interfaces;

/// <summary>
/// Provides the current UTC timestamp for application workflows and auditing.
/// </summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
