using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Admin;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController : ApiControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _adminService = adminService;
    }

    [HttpGet("verifications/pending")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PendingVerificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingVerifications([FromQuery] PagedRequest paging, CancellationToken cancellationToken)
    {
        var result = await _adminService.GetPendingVerificationsAsync(paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<PendingVerificationDto>>.Ok(result));
    }

    [HttpPost("verifications/{id:guid}/approve")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ApproveVerification(Guid id, CancellationToken cancellationToken)
    {
        await _adminService.ApproveVerificationAsync(CurrentUserId, id, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Verification approved."));
    }

    [HttpPost("verifications/{id:guid}/reject")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectVerification(
        Guid id,
        [FromBody] RejectVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await _adminService.RejectVerificationAsync(CurrentUserId, id, request, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Verification rejected."));
    }

    [HttpPost("users/{userId:guid}/suspend")]
    [ProducesResponseType(typeof(ApiResponse<AccountStatusChangeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SuspendUser(Guid userId, CancellationToken cancellationToken)
    {
        var result = await _adminService.SuspendUserAsync(CurrentUserId, userId, cancellationToken);
        return Ok(ApiResponse<AccountStatusChangeDto>.Ok(result));
    }

    [HttpPost("users/{userId:guid}/reactivate")]
    [ProducesResponseType(typeof(ApiResponse<AccountStatusChangeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReactivateUser(Guid userId, CancellationToken cancellationToken)
    {
        var result = await _adminService.ReactivateUserAsync(CurrentUserId, userId, cancellationToken);
        return Ok(ApiResponse<AccountStatusChangeDto>.Ok(result));
    }
}
