using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Waitlists;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/donations/{donationId:guid}/waitlist")]
public sealed class WaitlistsController : ApiControllerBase
{
    private readonly IWaitlistService _waitlistService;

    public WaitlistsController(IWaitlistService waitlistService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _waitlistService = waitlistService;
    }

    [HttpPost]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<WaitlistEntryDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Join(
        Guid donationId,
        [FromBody] JoinWaitlistRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _waitlistService.JoinAsync(CurrentUserId, donationId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<WaitlistEntryDto>.Ok(result));
    }

    [HttpDelete("me")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Leave(Guid donationId, CancellationToken cancellationToken)
    {
        await _waitlistService.LeaveAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Removed from waitlist."));
    }

    [HttpGet("me")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<WaitlistEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyEntry(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _waitlistService.GetMyEntryAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<WaitlistEntryDto>.Ok(result));
    }

    [HttpGet]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<WaitlistEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForDonation(
        Guid donationId,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _waitlistService.GetForDonationAsync(CurrentUserId, donationId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<WaitlistEntryDto>>.Ok(result));
    }
}
