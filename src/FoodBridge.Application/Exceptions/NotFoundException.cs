namespace FoodBridge.Application.Exceptions;

/// <summary>
/// Represents an error raised when a requested resource cannot be found.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string resourceName, object key)
        : base($"{resourceName} with identifier '{key}' was not found.")
    {
    }
}
