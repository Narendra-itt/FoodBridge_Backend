namespace FoodBridge.Domain.Enums;

public enum NotificationType
{
    AccountVerification = 1,
    AccountStatusChanged = 2,
    DonationPublished = 3,
    DonationUpdated = 4,
    DonationExpiring = 5,
    DonationCancelled = 6,
    RequestSubmitted = 7,
    RequestAccepted = 8,
    RequestPartiallyAccepted = 9,
    RequestDeclined = 10,
    RequestCancelled = 11,
    PickupReminder = 12,
    HandoverConfirmed = 13,
    DiscrepancyReported = 14,
    NoShowRecorded = 15,
    WaitlistOffer = 16,
    ComplaintSubmitted = 17,
    ComplaintResolved = 18
}
