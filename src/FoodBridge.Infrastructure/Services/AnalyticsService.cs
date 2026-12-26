using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.Analytics;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoodBridge.Infrastructure.Services;

public sealed class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ImpactEstimationOptions _estimationOptions;

    public AnalyticsService(
        ApplicationDbContext dbContext,
        IOptions<ImpactEstimationOptions> estimationOptions)
    {
        _dbContext = dbContext;
        _estimationOptions = estimationOptions.Value;
    }

    public async Task<DonorAnalyticsDto> GetDonorAnalyticsAsync(
        Guid userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var donor = await _dbContext.Donors.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        var donationsQuery = _dbContext.Donations.AsNoTracking().Where(d => d.DonorId == donor.DonorId);
        if (from.HasValue) donationsQuery = donationsQuery.Where(d => d.PreparedAt >= from.Value);
        if (to.HasValue) donationsQuery = donationsQuery.Where(d => d.PreparedAt <= to.Value);

        var donations = await donationsQuery.ToListAsync(cancellationToken);
        var donationIds = donations.Select(d => d.DonationId).ToList();

        var completedRequests = await _dbContext.DonationRequests
            .AsNoTracking()
            .Include(r => r.Donation)
            .Where(r => donationIds.Contains(r.DonationId)
                     && r.Status == DonationRequestStatus.Completed
                     && r.ActualQuantity != null)
            .ToListAsync(cancellationToken);

        var totalDonated = donations.Sum(d => d.Quantity);
        var totalRescued = completedRequests.Sum(r => r.ActualQuantity ?? 0m);
        var completedDonationsCount = completedRequests.Select(r => r.DonationId).Distinct().Count();
        var expiredCount = donations.Count(d => d.Status == DonationStatus.Expired);
        var completionRate = donations.Count == 0 ? 0.0 : Math.Round((double)completedDonationsCount / donations.Count * 100.0, 2);

        var avgPickupMinutes = completedRequests
            .Where(r => r.DonorConfirmedAt.HasValue)
            .Select(r => (r.DonorConfirmedAt!.Value - r.CreatedAt).TotalMinutes)
            .DefaultIfEmpty(0)
            .Average();

        var categories = donations
            .GroupBy(d => d.Category)
            .Select(g => new CategoryBreakdownDto(g.Key, g.Count(), g.Sum(x => x.Quantity)))
            .OrderByDescending(c => c.TotalQuantity)
            .ToList();

        var trends = BuildMonthlyTrends(completedRequests);

        return new DonorAnalyticsDto(
            donations.Count,
            completedDonationsCount,
            expiredCount,
            totalDonated,
            totalRescued,
            completionRate,
            Math.Round(avgPickupMinutes, 1),
            categories,
            trends,
            BuildEstimatedImpact(totalRescued));
    }

    public async Task<RecipientAnalyticsDto> GetRecipientAnalyticsAsync(
        Guid userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _dbContext.RecipientOrganizations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var requestsQuery = _dbContext.DonationRequests
            .AsNoTracking()
            .Include(r => r.Donation)
            .Where(r => r.RecipientId == recipient.RecipientId);

        if (from.HasValue) requestsQuery = requestsQuery.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue) requestsQuery = requestsQuery.Where(r => r.CreatedAt <= to.Value);

        var requests = await requestsQuery.ToListAsync(cancellationToken);
        var acceptedOrCompleted = requests.Count(r =>
            r.Status is DonationRequestStatus.Accepted
                or DonationRequestStatus.PartiallyAccepted
                or DonationRequestStatus.AwaitingPickup
                or DonationRequestStatus.Completed);

        var completed = requests
            .Where(r => r.Status == DonationRequestStatus.Completed && r.ActualQuantity.HasValue)
            .ToList();

        var totalReceived = completed.Sum(r => r.ActualQuantity ?? 0m);
        var acceptanceRate = requests.Count == 0 ? 0.0 : Math.Round((double)acceptedOrCompleted / requests.Count * 100.0, 2);

        var avgCollectionMinutes = completed
            .Where(r => r.RecipientConfirmedAt.HasValue)
            .Select(r => (r.RecipientConfirmedAt!.Value - r.CreatedAt).TotalMinutes)
            .DefaultIfEmpty(0)
            .Average();

        var categories = completed
            .GroupBy(r => r.Donation.Category)
            .Select(g => new CategoryBreakdownDto(g.Key, g.Count(), g.Sum(x => x.ActualQuantity ?? 0m)))
            .OrderByDescending(c => c.TotalQuantity)
            .ToList();

        var trends = BuildMonthlyTrends(completed);

        return new RecipientAnalyticsDto(
            requests.Count,
            acceptedOrCompleted,
            completed.Count,
            totalReceived,
            acceptanceRate,
            Math.Round(avgCollectionMinutes, 1),
            categories,
            trends,
            BuildEstimatedImpact(totalReceived));
    }

    public async Task<AdminAnalyticsDto> GetAdminAnalyticsAsync(
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var totalDonors = await _dbContext.Donors.AsNoTracking().CountAsync(cancellationToken);
        var totalRecipients = await _dbContext.RecipientOrganizations.AsNoTracking().CountAsync(cancellationToken);

        var donationsQuery = _dbContext.Donations.AsNoTracking().AsQueryable();
        if (from.HasValue) donationsQuery = donationsQuery.Where(d => d.PreparedAt >= from.Value);
        if (to.HasValue) donationsQuery = donationsQuery.Where(d => d.PreparedAt <= to.Value);

        var donations = await donationsQuery.ToListAsync(cancellationToken);
        var activeDonations = donations.Count(d =>
            d.Status is DonationStatus.Available or DonationStatus.PartiallyReserved or DonationStatus.FullyReserved);
        var expiredDonations = donations.Count(d => d.Status == DonationStatus.Expired);

        var completedQuery = _dbContext.DonationRequests
            .AsNoTracking()
            .Include(r => r.Donation).ThenInclude(d => d.Donor)
            .Include(r => r.RecipientOrganization)
            .Where(r => r.Status == DonationRequestStatus.Completed && r.ActualQuantity != null);

        if (from.HasValue) completedQuery = completedQuery.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue) completedQuery = completedQuery.Where(r => r.CreatedAt <= to.Value);

        var completed = await completedQuery.ToListAsync(cancellationToken);
        var totalRescued = completed.Sum(r => r.ActualQuantity ?? 0m);
        var completedDonationCount = completed.Select(r => r.DonationId).Distinct().Count();

        var categories = completed
            .GroupBy(r => r.Donation.Category)
            .Select(g => new CategoryBreakdownDto(g.Key, g.Count(), g.Sum(x => x.ActualQuantity ?? 0m)))
            .OrderByDescending(c => c.TotalQuantity)
            .ToList();

        var topDonors = completed
            .GroupBy(r => new { r.Donation.DonorId, r.Donation.Donor.BusinessName })
            .Select(g => new TopParticipantDto(g.Key.DonorId, g.Key.BusinessName, g.Count(), g.Sum(x => x.ActualQuantity ?? 0m)))
            .OrderByDescending(t => t.TotalQuantity)
            .Take(5)
            .ToList();

        var topRecipients = completed
            .GroupBy(r => new { r.RecipientId, r.RecipientOrganization.OrganizationName })
            .Select(g => new TopParticipantDto(g.Key.RecipientId, g.Key.OrganizationName, g.Count(), g.Sum(x => x.ActualQuantity ?? 0m)))
            .OrderByDescending(t => t.TotalQuantity)
            .Take(5)
            .ToList();

        return new AdminAnalyticsDto(
            totalDonors,
            totalRecipients,
            activeDonations,
            completedDonationCount,
            expiredDonations,
            totalRescued,
            categories,
            BuildMonthlyTrends(completed),
            topDonors,
            topRecipients,
            BuildEstimatedImpact(totalRescued));
    }

    private EstimatedImpactDto BuildEstimatedImpact(decimal actualRescuedQuantity)
    {
        var estimatedMeals = Math.Round(actualRescuedQuantity * _estimationOptions.MealsPerUnit, 2);
        var estimatedCo2 = Math.Round(actualRescuedQuantity * _estimationOptions.Co2KgPerUnit, 2);
        return new EstimatedImpactDto(
            estimatedMeals,
            estimatedCo2,
            $"Estimated using configurable conversion factors ({_estimationOptions.MealsPerUnit} meals/unit, {_estimationOptions.Co2KgPerUnit} kg CO2e/unit).",
            IsEstimated: true);
    }

    private static IReadOnlyList<MonthlyTrendDto> BuildMonthlyTrends(
        IReadOnlyCollection<Domain.Entities.DonationRequest> completed) =>
        completed
            .GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new MonthlyTrendDto(
                g.Key.Year,
                g.Key.Month,
                g.Count(),
                g.Sum(x => x.ActualQuantity ?? 0m)))
            .ToList();
}
