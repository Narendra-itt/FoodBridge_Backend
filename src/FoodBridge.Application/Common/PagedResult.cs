namespace FoodBridge.Application.Common;

/// <summary>
/// Represents a paginated collection response.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyCollection<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
