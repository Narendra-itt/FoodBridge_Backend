using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Feedback;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize(Roles = "Donor,RecipientOrganization")]
[Route("api/requests/{requestId:guid}/feedback")]
public sealed class FeedbackController : ApiControllerBase
{
    private readonly IFeedbackService _feedbackService;

    public FeedbackController(IFeedbackService feedbackService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _feedbackService = feedbackService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<FeedbackDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit(
        Guid requestId,
        [FromBody] SubmitFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _feedbackService.SubmitAsync(CurrentUserId, requestId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<FeedbackDto>.Ok(result, "Feedback submitted."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FeedbackDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _feedbackService.GetForRequestAsync(CurrentUserId, requestId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<FeedbackDto>>.Ok(result));
    }
}
