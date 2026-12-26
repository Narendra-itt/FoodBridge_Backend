using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Pickups;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/requests/{requestId:guid}/pickup")]
public sealed class PickupsController : ApiControllerBase
{
    private readonly IPickupService _pickupService;

    public PickupsController(IPickupService pickupService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _pickupService = pickupService;
    }

    [HttpPost("confirm-donor")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<PickupOutcomeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmDonor(
        Guid requestId,
        [FromBody] ConfirmHandoverRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _pickupService.ConfirmDonorHandoverAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<PickupOutcomeDto>.Ok(result));
    }

    [HttpPost("confirm-recipient")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<PickupOutcomeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmRecipient(
        Guid requestId,
        [FromBody] ConfirmHandoverRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _pickupService.ConfirmRecipientHandoverAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<PickupOutcomeDto>.Ok(result));
    }

    [HttpPost("no-show")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<PickupOutcomeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReportNoShow(
        Guid requestId,
        [FromBody] ReportNoShowRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await _pickupService.ReportNoShowAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<PickupOutcomeDto>.Ok(result));
    }

    [HttpPost("discrepancy")]
    [Authorize(Roles = "Donor,RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<PickupOutcomeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReportDiscrepancy(
        Guid requestId,
        [FromBody] ReportDiscrepancyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _pickupService.ReportDiscrepancyAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<PickupOutcomeDto>.Ok(result));
    }
}
