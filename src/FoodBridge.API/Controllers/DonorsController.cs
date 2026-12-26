using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Donors;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize(Roles = "Donor")]
[Route("api/donors")]
public sealed class DonorsController : ApiControllerBase
{
    private readonly IDonorService _donorService;

    public DonorsController(IDonorService donorService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _donorService = donorService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<DonorProfileDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateDonorProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _donorService.CreateProfileAsync(CurrentUserId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DonorProfileDto>.Ok(result));
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<DonorProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var result = await _donorService.GetMyProfileAsync(CurrentUserId, cancellationToken);
        return Ok(ApiResponse<DonorProfileDto>.Ok(result));
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<DonorProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateDonorProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _donorService.UpdateMyProfileAsync(CurrentUserId, request, cancellationToken);
        return Ok(ApiResponse<DonorProfileDto>.Ok(result));
    }
}
