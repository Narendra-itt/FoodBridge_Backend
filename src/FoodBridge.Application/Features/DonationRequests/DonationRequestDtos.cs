using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.DonationRequests;

public sealed record SubmitDonationRequestDto(
    decimal RequestedQuantity,
    DateTimeOffset? ExpectedArrivalAt);

public sealed record AcceptDonationRequestDto(
    decimal? ApprovedQuantity = null);

public sealed record AdjustDonationRequestDto(
    decimal AdjustedQuantity);

public sealed record DeclineDonationRequestDto(
    string? Reason = null);

public sealed record PartyContactDto(
    string Name,
    string Email,
    string? Address = null);

public sealed record DonationRequestDto(
    Guid RequestId,
    Guid DonationId,
    Guid RecipientId,
    string RecipientOrganizationName,
    decimal RequestedQuantity,
    decimal? ApprovedQuantity,
    decimal? ActualQuantity,
    DonationRequestStatus Status,
    DateTimeOffset? ExpectedArrivalAt,
    DateTimeOffset CreatedAt,
    string? DecisionReason,
    bool RequiresRecipientConfirmation = false,
    PartyContactDto? DonorContact = null,
    PartyContactDto? RecipientContact = null);
