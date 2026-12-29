using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Reports;

public sealed class ReportService : IReportService
{
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository _requestRepository;

    public ReportService(
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        IDonationRepository donationRepository,
        IDonationRequestRepository requestRepository)
    {
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
    }

    public async Task<PagedResult<DonationHistoryItemDto>> GetDonationHistoryAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var skip = (page - 1) * size;

        if (role == UserRole.RecipientOrganization)
        {
            var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("RecipientOrganization", userId);

            var requests = await _requestRepository.GetByRecipientIdAsync(recipient.RecipientId, 0, int.MaxValue, cancellationToken);
            var filtered = requests
                .Where(r => (!filter.From.HasValue || r.CreatedAt >= filter.From.Value)
                         && (!filter.To.HasValue || r.CreatedAt <= filter.To.Value))
                .Select(r => new DonationHistoryItemDto(
                    r.RequestId,
                    r.Donation?.FoodName ?? string.Empty,
                    r.Donation?.Category ?? string.Empty,
                    r.ActualQuantity ?? r.ApprovedQuantity ?? r.RequestedQuantity,
                    r.Donation?.Unit ?? string.Empty,
                    r.Status.ToString(),
                    r.CreatedAt))
                .ToList();

            return new PagedResult<DonationHistoryItemDto>(
                filtered.Skip(skip).Take(size).ToList(),
                filtered.Count,
                page,
                size);
        }

        Guid? donorId = null;
        if (role == UserRole.Donor)
        {
            var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("Donor", userId);
            donorId = donor.DonorId;
        }
        else if (role != UserRole.Admin)
        {
            throw new ForbiddenException("Your role does not have access to donation reports.");
        }

        var donations = await _donationRepository.GetForReportAsync(donorId, filter.From, filter.To, cancellationToken);
        var items = donations.Select(d => new DonationHistoryItemDto(
            d.DonationId,
            d.FoodName,
            d.Category,
            d.Quantity,
            d.Unit,
            d.Status.ToString(),
            d.PreparedAt)).ToList();

        return new PagedResult<DonationHistoryItemDto>(
            items.Skip(skip).Take(size).ToList(),
            items.Count,
            page,
            size);
    }

    public async Task<ImpactReportDto> GetImpactReportAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        Guid? donorId = null;
        Guid? recipientId = null;

        if (role == UserRole.Donor)
        {
            var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("Donor", userId);
            donorId = donor.DonorId;
        }
        else if (role == UserRole.RecipientOrganization)
        {
            var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("RecipientOrganization", userId);
            recipientId = recipient.RecipientId;
        }
        else if (role != UserRole.Admin)
        {
            throw new ForbiddenException("Your role does not have access to impact reports.");
        }

        var completedRequests = await _requestRepository.GetCompletedForImpactAsync(
            donorId,
            recipientId,
            filter.From,
            filter.To,
            cancellationToken);

        var distinctCompletedDonations = completedRequests
            .Select(r => r.DonationId)
            .Distinct()
            .Count();

        var totalRescued = completedRequests.Sum(r => r.ActualQuantity ?? 0m);

        return new ImpactReportDto(
            distinctCompletedDonations,
            completedRequests.Count,
            totalRescued,
            filter.From,
            filter.To);
    }

    public async Task<string> ExportDonationsCsvAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DonationHistoryItemDto> items;
        if (role == UserRole.RecipientOrganization)
        {
            var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("RecipientOrganization", userId);

            var requests = await _requestRepository.GetByRecipientIdAsync(recipient.RecipientId, 0, int.MaxValue, cancellationToken);
            items = requests
                .Where(r => (!filter.From.HasValue || r.CreatedAt >= filter.From.Value)
                         && (!filter.To.HasValue || r.CreatedAt <= filter.To.Value))
                .Select(r => new DonationHistoryItemDto(
                    r.RequestId,
                    r.Donation?.FoodName ?? string.Empty,
                    r.Donation?.Category ?? string.Empty,
                    r.ActualQuantity ?? r.ApprovedQuantity ?? r.RequestedQuantity,
                    r.Donation?.Unit ?? string.Empty,
                    r.Status.ToString(),
                    r.CreatedAt))
                .ToList();
        }
        else
        {
            Guid? donorId = null;
            if (role == UserRole.Donor)
            {
                var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
                    ?? throw new NotFoundException("Donor", userId);
                donorId = donor.DonorId;
            }
            else if (role != UserRole.Admin)
            {
                throw new ForbiddenException("Your role does not have access to donation reports.");
            }

            var donations = await _donationRepository.GetForReportAsync(donorId, filter.From, filter.To, cancellationToken);
            items = donations.Select(d => new DonationHistoryItemDto(
                d.DonationId,
                d.FoodName,
                d.Category,
                d.Quantity,
                d.Unit,
                d.Status.ToString(),
                d.PreparedAt)).ToList();
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Id,FoodName,Category,Quantity,Unit,Status,TimestampUtc");
        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(item.Id.ToString()),
                EscapeCsv(item.FoodName),
                EscapeCsv(item.Category),
                item.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture),
                EscapeCsv(item.Unit),
                EscapeCsv(item.Status),
                EscapeCsv(item.Timestamp.ToUniversalTime().ToString("O"))));
        }

        return sb.ToString();
    }

    public async Task<string> ExportImpactCsvAsync(
        Guid userId,
        UserRole role,
        ReportFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        var impact = await GetImpactReportAsync(userId, role, filter, cancellationToken);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("CompletedDonationsCount,CompletedRequestsCount,TotalRescuedQuantity,FromUtc,ToUtc");
        sb.AppendLine(string.Join(",",
            impact.CompletedDonationsCount,
            impact.CompletedRequestsCount,
            impact.TotalRescuedQuantity.ToString(System.Globalization.CultureInfo.InvariantCulture),
            EscapeCsv(impact.From?.ToUniversalTime().ToString("O") ?? string.Empty),
            EscapeCsv(impact.To?.ToUniversalTime().ToString("O") ?? string.Empty)));

        return sb.ToString();
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "\"\"";

        var neutralized = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            ? $"'{value}"
            : value;
        var sanitized = neutralized.Replace("\"", "\"\"");
        return $"\"{sanitized}\"";
    }
}
