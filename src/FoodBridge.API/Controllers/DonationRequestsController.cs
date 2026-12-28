using FoodBridge.Application.Common;
using FoodBridge.Application.Features.DonationRequests;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
public sealed class DonationRequestsController : ApiControllerBase
{
    private readonly IDonationRequestService _requestService;

    public DonationRequestsController(IDonationRequestService requestService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _requestService = requestService;
    }

    [HttpPost("api/donations/{donationId:guid}/requests")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit(
        Guid donationId,
        [FromBody] SubmitDonationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _requestService.SubmitAsync(CurrentUserId, donationId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DonationRequestDto>.Ok(result));
    }

    [HttpGet("api/requests/mine")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DonationRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRequests([FromQuery] PagedRequest paging, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetMyRequestsAsync(CurrentUserId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<DonationRequestDto>>.Ok(result));
    }

    [HttpGet("api/donations/{donationId:guid}/requests")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DonationRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForDonation(
        Guid donationId,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _requestService.GetRequestsForDonationAsync(CurrentUserId, donationId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<DonationRequestDto>>.Ok(result));
    }

    [HttpPost("api/requests/{requestId:guid}/accept")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(
        Guid requestId,
        [FromBody] AcceptDonationRequestDto? request,
        CancellationToken cancellationToken)
    {
        var result = await _requestService.AcceptAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<DonationRequestDto>.Ok(result));
    }

    [HttpPost("api/requests/{requestId:guid}/adjust")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Adjust(
        Guid requestId,
        [FromBody] AdjustDonationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _requestService.AdjustAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<DonationRequestDto>.Ok(result));
    }

    [HttpPost("api/requests/{requestId:guid}/confirm-adjustment")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmAdjustment(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _requestService.ConfirmAdjustmentAsync(CurrentUserId, requestId, cancellationToken);
        return Ok(ApiResponse<DonationRequestDto>.Ok(result, "Adjusted quantity confirmed."));
    }

    [HttpPost("api/requests/{requestId:guid}/decline")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Decline(
        Guid requestId,
        [FromBody] DeclineDonationRequestDto? request,
        CancellationToken cancellationToken)
    {
        var result = await _requestService.DeclineAsync(CurrentUserId, requestId, request, cancellationToken);
        return Ok(ApiResponse<DonationRequestDto>.Ok(result));
    }

    [HttpPost("api/requests/{requestId:guid}/cancel")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<DonationRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _requestService.CancelAsync(CurrentUserId, requestId, cancellationToken);
        return Ok(ApiResponse<DonationRequestDto>.Ok(result));
    }
}
