namespace FoodBridge.Application.Exceptions;

/// <summary>
/// Represents an authentication failure (HTTP 401).
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }
}
