using FoodBridge.Application.Features.DonationRequests;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Pickups;

public sealed record ConfirmHandoverRequest(
    decimal ActualQuantity,
    string? EvidenceReference = null);

public sealed record ReportNoShowRequest(
    string? Notes = null);

public sealed record ReportDiscrepancyRequest(
    decimal ReportedQuantity,
    string Reason);

public sealed record PickupOutcomeDto(
    Guid RequestId,
    DonationRequestStatus RequestStatus,
    PickupStatus PickupStatus,
    decimal? ActualQuantity,
    decimal? DonorReportedQuantity,
    decimal? RecipientReportedQuantity,
    DateTimeOffset? HandoverAt,
    DateTimeOffset? NoShowAt,
    string? DiscrepancyNotes,
    PartyContactDto? DonorContact = null,
    PartyContactDto? RecipientContact = null);
