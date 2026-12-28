using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Admin;
using FoodBridge.Application.Features.Reliability;
using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController : ApiControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IReliabilityScoreService _reliabilityScoreService;

    public AdminController(
        IAdminService adminService,
        IReliabilityScoreService reliabilityScoreService,
        ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _adminService = adminService;
        _reliabilityScoreService = reliabilityScoreService;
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
    public async Task<IActionResult> SuspendUser(
        Guid userId,
        [FromBody] SuspendUserRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.SuspendUserAsync(CurrentUserId, userId, request, cancellationToken);
        return Ok(ApiResponse<AccountStatusChangeDto>.Ok(result));
    }

    [HttpPost("users/{userId:guid}/reactivate")]
    [ProducesResponseType(typeof(ApiResponse<AccountStatusChangeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReactivateUser(Guid userId, CancellationToken cancellationToken)
    {
        var result = await _adminService.ReactivateUserAsync(CurrentUserId, userId, cancellationToken);
        return Ok(ApiResponse<AccountStatusChangeDto>.Ok(result));
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] FoodBridge.Domain.Enums.UserRole? role,
        [FromQuery] FoodBridge.Domain.Enums.AccountStatus? status,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetUsersAsync(role, status, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminUserDto>>.Ok(result));
    }

    [HttpGet("donations")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminDonationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDonations(
        [FromQuery] FoodBridge.Domain.Enums.DonationStatus? status,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetDonationsAsync(status, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminDonationDto>>.Ok(result));
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] string? entityType,
        [FromQuery] Guid? actorUserId,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.GetAuditLogsAsync(entityType, actorUserId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(result));
    }

    [HttpGet("food-safety-policies")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FoodSafetyPolicyDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFoodSafetyPolicies(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetFoodSafetyPoliciesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<FoodSafetyPolicyDto>>.Ok(result));
    }

    [HttpPut("food-safety-policies/{policyId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<FoodSafetyPolicyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateFoodSafetyPolicy(
        Guid policyId,
        [FromBody] UpdateFoodSafetyPolicyRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _adminService.UpdateFoodSafetyPolicyAsync(CurrentUserId, policyId, request, cancellationToken);
        return Ok(ApiResponse<FoodSafetyPolicyDto>.Ok(result, "Food safety policy updated."));
    }

    [HttpGet("recipients/{recipientId:guid}/reliability")]
    [ProducesResponseType(typeof(ApiResponse<ReliabilityBreakdownDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecipientReliability(Guid recipientId, CancellationToken cancellationToken)
    {
        var result = await _reliabilityScoreService.GetRecipientReliabilityAsync(recipientId, cancellationToken);
        return Ok(ApiResponse<ReliabilityBreakdownDto>.Ok(result));
    }

    [HttpPut("recipients/{recipientId:guid}/reliability")]
    [ProducesResponseType(typeof(ApiResponse<ReliabilityBreakdownDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> OverrideRecipientReliability(
        Guid recipientId,
        [FromBody] AdminReliabilityOverrideRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _reliabilityScoreService.OverrideScoreAsync(CurrentUserId, recipientId, request, cancellationToken);
        return Ok(ApiResponse<ReliabilityBreakdownDto>.Ok(result, "Recipient reliability score updated."));
    }

    [HttpGet("reliability/appeals")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ReliabilityAppealDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReliabilityAppeals(
        [FromQuery] ReliabilityAppealStatus? status,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _reliabilityScoreService.GetAppealsAsync(status, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<ReliabilityAppealDto>>.Ok(result));
    }

    [HttpPost("reliability/appeals/{appealId:guid}/resolve")]
    [ProducesResponseType(typeof(ApiResponse<ReliabilityAppealDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolveReliabilityAppeal(
        Guid appealId,
        [FromBody] ResolveReliabilityAppealRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _reliabilityScoreService.ResolveAppealAsync(CurrentUserId, appealId, request, cancellationToken);
        return Ok(ApiResponse<ReliabilityAppealDto>.Ok(result, "Reliability appeal resolved."));
    }
}
