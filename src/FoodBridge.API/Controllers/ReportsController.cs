using FoodBridge.Application.Common;
using FoodBridge.Application.Features.Reports;
using FoodBridge.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.API.Controllers;

[Authorize]
[Route("api/reports")]
public sealed class ReportsController : ApiControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService, ICurrentUserService currentUserService)
        : base(currentUserService)
    {
        _reportService = reportService;
    }

    [HttpGet("donations")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DonationHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDonationsReport(
        [FromQuery] ReportFilterQuery filter,
        [FromQuery] PagedRequest paging,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetDonationHistoryAsync(CurrentUserId, CurrentUserRole, filter, paging, cancellationToken);
        return Ok(ApiResponse<PagedResult<DonationHistoryItemDto>>.Ok(result));
    }

    [HttpGet("impact")]
    [ProducesResponseType(typeof(ApiResponse<ImpactReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetImpactReport(
        [FromQuery] ReportFilterQuery filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetImpactReportAsync(CurrentUserId, CurrentUserRole, filter, cancellationToken);
        return Ok(ApiResponse<ImpactReportDto>.Ok(result));
    }

    [HttpGet("donations/export")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportDonationsCsv(
        [FromQuery] ReportFilterQuery filter,
        CancellationToken cancellationToken)
    {
        var csv = await _reportService.ExportDonationsCsvAsync(CurrentUserId, CurrentUserRole, filter, cancellationToken);
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "donations-report.csv");
    }

    [HttpGet("impact/export")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportImpactCsv(
        [FromQuery] ReportFilterQuery filter,
        CancellationToken cancellationToken)
    {
        var csv = await _reportService.ExportImpactCsvAsync(CurrentUserId, CurrentUserRole, filter, cancellationToken);
        return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "impact-report.csv");
    }
}
