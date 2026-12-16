namespace FoodBridge.Domain.Enums;

public enum DonationStatus
{
    Draft = 1,
    Available = 2,
    PartiallyReserved = 3,
    FullyReserved = 4,
    AwaitingPickup = 5,
    Completed = 6,
    Paused = 7,
    Cancelled = 8,
    Expired = 9,
    Rejected = 10,
    Closed = 11
}
