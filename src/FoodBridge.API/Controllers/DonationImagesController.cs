using FoodBridge.Application.Common;
using FoodBridge.Application.Features.DonationImages;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
public sealed class DonationImagesController : ApiControllerBase
{
    private readonly IDonationImageService _imageService;

    public DonationImagesController(IDonationImageService imageService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _imageService = imageService;
    }

    [HttpPost("api/donations/{donationId:guid}/images")]
    [Authorize(Roles = "Donor")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<DonationImageDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload(
        Guid donationId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null)
            return BadRequest(ApiResponse<object?>.Fail("An image file is required."));

        await using var stream = file.OpenReadStream();
        var result = await _imageService.UploadAsync(
            CurrentUserId,
            donationId,
            file.FileName,
            file.ContentType,
            file.Length,
            stream,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<DonationImageDto>.Ok(result));
    }

    [HttpGet("api/donations/{donationId:guid}/images")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DonationImageDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForDonation(Guid donationId, CancellationToken cancellationToken)
    {
        var result = await _imageService.GetByDonationIdAsync(CurrentUserId, CurrentUserRole, donationId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<DonationImageDto>>.Ok(result));
    }

    [HttpGet("api/donations/images/{imageId:guid}")]
    public async Task<IActionResult> Download(Guid imageId, CancellationToken cancellationToken)
    {
        var file = await _imageService.DownloadAsync(CurrentUserId, CurrentUserRole, imageId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpDelete("api/donations/images/{imageId:guid}")]
    [Authorize(Roles = "Donor")]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid imageId, CancellationToken cancellationToken)
    {
        await _imageService.DeleteAsync(CurrentUserId, imageId, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Image deleted."));
    }
}
