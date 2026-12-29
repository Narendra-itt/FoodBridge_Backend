using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Complaints;
using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
public sealed class ComplaintsController : ApiControllerBase
{
    private readonly IComplaintService _complaintService;

    public ComplaintsController(IComplaintService complaintService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _complaintService = complaintService;
    }

    [HttpPost("/api/complaints")]
    [Authorize(Roles = "Donor,RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit(
        [FromBody] CreateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.SubmitAsync(CurrentUserId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ComplaintDto>.Ok(result, "Complaint submitted."));
    }

    [HttpGet("/api/complaints/mine")]
    [Authorize(Roles = "Donor,RecipientOrganization")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ComplaintDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromQuery] PagedRequest paging, CancellationToken cancellationToken)
    {
        var result = await _complaintService.GetMineAsync(CurrentUserId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<ComplaintDto>>.Ok(result));
    }

    [HttpGet("/api/admin/complaints")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ComplaintDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllForAdmin(
        [FromQuery] ComplaintStatus? status,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.GetAllForAdminAsync(status, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<ComplaintDto>>.Ok(result));
    }

    [HttpPost("/api/admin/complaints/{complaintId:guid}/resolve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve(
        Guid complaintId,
        [FromBody] ResolveComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.ResolveAsync(CurrentUserId, complaintId, request, cancellationToken);
        return Ok(ApiResponse<ComplaintDto>.Ok(result, "Complaint updated."));
    }
}
