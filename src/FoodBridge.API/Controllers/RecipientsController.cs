using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Recipients;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize(Roles = "RecipientOrganization")]
[Route("api/recipients")]
public sealed class RecipientsController : ApiControllerBase
{
    private readonly IRecipientService _recipientService;

    public RecipientsController(IRecipientService recipientService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _recipientService = recipientService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RecipientProfileDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateRecipientProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _recipientService.CreateProfileAsync(CurrentUserId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<RecipientProfileDto>.Ok(result));
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<RecipientProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var result = await _recipientService.GetMyProfileAsync(CurrentUserId, cancellationToken);
        return Ok(ApiResponse<RecipientProfileDto>.Ok(result));
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<RecipientProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateRecipientProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _recipientService.UpdateMyProfileAsync(CurrentUserId, request, cancellationToken);
        return Ok(ApiResponse<RecipientProfileDto>.Ok(result));
    }
}
