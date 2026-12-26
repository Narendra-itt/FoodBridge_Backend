namespace FoodBridge.Application.Exceptions;

/// <summary>
/// Represents a state or concurrency conflict (HTTP 409).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }

    public ConflictException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
