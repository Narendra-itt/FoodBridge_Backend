namespace FoodBridge.Application.Interfaces;

/// <summary>
/// Replaceable geospatial distance calculator.
/// </summary>
public interface IGeospatialService
{
    double CalculateDistanceKm(
        decimal latitude1,
        decimal longitude1,
        decimal latitude2,
        decimal longitude2);
}
