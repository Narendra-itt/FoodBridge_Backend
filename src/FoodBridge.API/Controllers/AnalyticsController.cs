using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Analytics;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/analytics")]
public sealed class AnalyticsController : ApiControllerBase
{
    private readonly IAnalyticsService _analyticsService;

    public AnalyticsController(IAnalyticsService analyticsService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _analyticsService = analyticsService;
    }

    [HttpGet("donor")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonorAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDonorAnalytics(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var result = await _analyticsService.GetDonorAnalyticsAsync(CurrentUserId, from, to, cancellationToken);
        return Ok(ApiResponse<DonorAnalyticsDto>.Ok(result));
    }

    [HttpGet("recipient")]
    [Authorize(Roles = "RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<RecipientAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecipientAnalytics(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var result = await _analyticsService.GetRecipientAnalyticsAsync(CurrentUserId, from, to, cancellationToken);
        return Ok(ApiResponse<RecipientAnalyticsDto>.Ok(result));
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AdminAnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdminAnalytics(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var result = await _analyticsService.GetAdminAnalyticsAsync(from, to, cancellationToken);
        return Ok(ApiResponse<AdminAnalyticsDto>.Ok(result));
    }
}
