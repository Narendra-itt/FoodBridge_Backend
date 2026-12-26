namespace FoodBridge.Application.Exceptions;

/// <summary>
/// Represents an authorization failure when an authenticated user lacks permission (HTTP 403).
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
