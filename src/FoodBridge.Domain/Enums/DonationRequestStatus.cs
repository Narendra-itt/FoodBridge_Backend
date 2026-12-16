namespace FoodBridge.Domain.Enums;

public enum DonationRequestStatus
{
    Pending = 1,
    Accepted = 2,
    PartiallyAccepted = 3,
    AwaitingPickup = 4,
    Completed = 5,
    Declined = 6,
    Cancelled = 7,
    Expired = 8,
    NoShow = 9,
    Disputed = 10
}
