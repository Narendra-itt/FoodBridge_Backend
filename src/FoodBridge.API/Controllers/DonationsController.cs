using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Donations;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/donations")]
public sealed class DonationsController : ApiControllerBase
{
    private readonly IDonationService _donationService;

    public DonationsController(IDonationService donationService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _donationService = donationService;
    }

    [HttpPost]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateDonationRequest request, CancellationToken cancellationToken)
    {
        var result = await _donationService.CreateAsync(CurrentUserId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DonationDto>.Ok(result));
    }

    [HttpGet("{donationId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.GetByIdAsync(donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpGet("mine")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DonationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromQuery] PagedRequest paging, CancellationToken cancellationToken)
    {
        var result = await _donationService.GetMineAsync(CurrentUserId, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<DonationDto>>.Ok(result));
    }

    [HttpPut("{donationId:guid}")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid donationId,
        [FromBody] UpdateDonationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _donationService.UpdateAsync(CurrentUserId, donationId, request, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpPost("{donationId:guid}/publish")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Publish(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.PublishAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpPost("{donationId:guid}/pause")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Pause(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.PauseAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpPost("{donationId:guid}/resume")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Resume(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.ResumeAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpPost("{donationId:guid}/close")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.CloseAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpPost("{donationId:guid}/cancel")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<DonationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _donationService.CancelAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<DonationDto>.Ok(result));
    }

    [HttpDelete("{donationId:guid}")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteDraft(Guid donationId, CancellationToken cancellationToken)
    {
        await _donationService.DeleteDraftAsync(CurrentUserId, donationId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Draft donation deleted."));
    }

    [HttpGet("nearby")]
    [Authorize(Roles = "Donor,RecipientOrganization,Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NearbyDonationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNearbyDonations(
        [FromQuery] NearbyDonationsQuery query,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _donationService.GetNearbyDonationsAsync(query, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<NearbyDonationDto>>.Ok(result));
    }

    [HttpGet("/api/donors/nearby")]
    [Authorize(Roles = "Donor,RecipientOrganization,Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NearbyDonorDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNearbyDonors(
        [FromQuery] decimal latitude,
        [FromQuery] decimal longitude,
        [FromQuery] double radiusKm = 25,
        [FromQuery] PagedRequest? paging = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _donationService.GetNearbyDonorsAsync(
            latitude,
            longitude,
            radiusKm,
            paging ?? new PagedRequest(),
            cancellationToken);
        return Ok(ApiResponse<PagedResult<NearbyDonorDto>>.Ok(result));
    }

    [HttpGet("/api/recipients/nearby")]
    [Authorize(Roles = "Donor,RecipientOrganization,Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NearbyRecipientDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNearbyRecipients(
        [FromQuery] Guid? donationId,
        [FromQuery] decimal? latitude,
        [FromQuery] decimal? longitude,
        [FromQuery] double? radiusKm,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _donationService.GetNearbyRecipientsAsync(
            CurrentUserId,
            donationId,
            latitude,
            longitude,
            radiusKm,
            paging,
            cancellationToken);
        return Ok(ApiResponse<PagedResult<NearbyRecipientDto>>.Ok(result));
    }
}
