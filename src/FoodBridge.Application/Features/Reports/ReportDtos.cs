namespace FoodBridge.Application.Features.Reports;

public sealed record ReportFilterQuery(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null);

public sealed record DonationHistoryItemDto(
    Guid Id,
    string FoodName,
    string Category,
    decimal Quantity,
    string Unit,
    string Status,
    DateTimeOffset Timestamp);

public sealed record ImpactReportDto(
    int CompletedDonationsCount,
    int CompletedRequestsCount,
    decimal TotalRescuedQuantity,
    DateTimeOffset? From,
    DateTimeOffset? To);
