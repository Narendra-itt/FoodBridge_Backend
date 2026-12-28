using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a physical pickup or service location belonging to a donor or recipient organization.
/// </summary>
public class Location
{
    private readonly List<Donation> _donations = [];

    protected Location()
    {
        Address = string.Empty;
    }

    public Location(
        Guid locationId,
        LocationOwnerType ownerType,
        Guid ownerId,
        string address,
        decimal latitude,
        decimal longitude)
    {
        if (locationId == Guid.Empty)
            throw new ArgumentException("Location ID cannot be empty.", nameof(locationId));
        if (ownerId == Guid.Empty)
            throw new ArgumentException("Owner ID cannot be empty.", nameof(ownerId));
        ValidateFields(address, latitude, longitude);

        LocationId = locationId;
        OwnerType = ownerType;
        OwnerId = ownerId;
        Address = address.Trim();
        Latitude = latitude;
        Longitude = longitude;
    }

    public Guid LocationId { get; private set; }
    public LocationOwnerType OwnerType { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Address { get; private set; }
    public decimal Latitude { get; private set; }
    public decimal Longitude { get; private set; }

    public IReadOnlyCollection<Donation> Donations => _donations.AsReadOnly();

    public void Update(string address, decimal latitude, decimal longitude)
    {
        ValidateFields(address, latitude, longitude);

        Address = address.Trim();
        Latitude = latitude;
        Longitude = longitude;
    }

    private static void ValidateFields(string address, decimal latitude, decimal longitude)
    {
        if (string.IsNullOrWhiteSpace(address))
            throw new ArgumentException("Address is required.", nameof(address));
        if (latitude is < -90m or > 90m)
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
        if (longitude is < -180m or > 180m)
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");
    }
}
