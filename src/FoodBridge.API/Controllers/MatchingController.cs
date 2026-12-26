using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Matching;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/matching")]
public sealed class MatchingController : ApiControllerBase
{
    private readonly IMatchingService _matchingService;

    public MatchingController(IMatchingService matchingService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _matchingService = matchingService;
    }

    [HttpGet("donations/{donationId:guid}/recipients")]
    [Authorize(Roles = "Donor,Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MatchedRecipientDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMatchedRecipients(
        Guid donationId,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _matchingService.GetMatchedRecipientsForDonationAsync(
            CurrentUserId,
            CurrentUserRole,
            donationId,
            paging,
            cancellationToken);
        return Ok(ApiResponse<PagedResult<MatchedRecipientDto>>.Ok(result));
    }

    [HttpGet("recipients/{recipientId:guid}/donations")]
    [Authorize(Roles = "RecipientOrganization,Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MatchedDonationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMatchedDonations(
        Guid recipientId,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _matchingService.GetMatchedDonationsForRecipientAsync(
            CurrentUserId,
            CurrentUserRole,
            recipientId,
            paging,
            cancellationToken);
        return Ok(ApiResponse<PagedResult<MatchedDonationDto>>.Ok(result));
    }

    [HttpGet("recommendations")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MatchingRecommendationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecommendations(
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _matchingService.GetRecommendationsAsync(
            CurrentUserId,
            CurrentUserRole,
            paging,
            cancellationToken);
        return Ok(ApiResponse<PagedResult<MatchingRecommendationDto>>.Ok(result));
    }
}
