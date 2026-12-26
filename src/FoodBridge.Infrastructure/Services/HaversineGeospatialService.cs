using FoodBridge.Application.Interfaces;

namespace FoodBridge.Infrastructure.Services;

/// <summary>
/// Replaceable geospatial distance calculator using the Haversine formula.
/// </summary>
public sealed class HaversineGeospatialService : IGeospatialService
{
    private const double EarthRadiusKm = 6371.0;

    public double CalculateDistanceKm(
        decimal latitude1,
        decimal longitude1,
        decimal latitude2,
        decimal longitude2)
    {
        var lat1Rad = DegreesToRadians((double)latitude1);
        var lat2Rad = DegreesToRadians((double)latitude2);
        var deltaLat = DegreesToRadians((double)(latitude2 - latitude1));
        var deltaLon = DegreesToRadians((double)(longitude2 - longitude1));

        var a = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2)
              + Math.Cos(lat1Rad) * Math.Cos(lat2Rad)
              * Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);
}
