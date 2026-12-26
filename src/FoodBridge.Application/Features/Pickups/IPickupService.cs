namespace FoodBridge.Application.Features.Pickups;

public interface IPickupService
{
    Task<PickupOutcomeDto> ConfirmDonorHandoverAsync(Guid userId, Guid requestId, ConfirmHandoverRequest request, CancellationToken cancellationToken = default);
    Task<PickupOutcomeDto> ConfirmRecipientHandoverAsync(Guid userId, Guid requestId, ConfirmHandoverRequest request, CancellationToken cancellationToken = default);
    Task<PickupOutcomeDto> ReportNoShowAsync(Guid userId, Guid requestId, ReportNoShowRequest? request, CancellationToken cancellationToken = default);
    Task<PickupOutcomeDto> ReportDiscrepancyAsync(Guid userId, Guid requestId, ReportDiscrepancyRequest request, CancellationToken cancellationToken = default);
}
