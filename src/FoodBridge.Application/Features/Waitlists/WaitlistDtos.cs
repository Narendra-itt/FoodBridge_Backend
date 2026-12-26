using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Waitlists;

public sealed record JoinWaitlistRequest(decimal RequestedQuantity);

public sealed record WaitlistEntryDto(
    Guid WaitlistEntryId,
    Guid DonationId,
    Guid RecipientId,
    string RecipientOrganizationName,
    decimal RequestedQuantity,
    int QueuePosition,
    WaitlistStatus Status,
    DateTimeOffset? OfferExpiresAt,
    DateTimeOffset CreatedAt);
