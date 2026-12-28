using FoodBridge.Application.Common;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Reports;

public interface IReportService
{
    Task<PagedResult<DonationHistoryItemDto>> GetDonationHistoryAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        PagedRequest paging,
        CancellationToken cancellationToken = default);

    Task<ImpactReportDto> GetImpactReportAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default);

    Task<string> ExportDonationsCsvAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default);

    Task<string> ExportImpactCsvAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default);
}
