using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Infrastructure.Repositories;

public sealed class DonationRepository : IDonationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public DonationRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<Donation?> GetByIdAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        _dbContext.Donations.FirstOrDefaultAsync(d => d.DonationId == donationId, cancellationToken);

    public Task<Donation?> GetByIdWithDetailsAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        _dbContext.Donations
            .Include(d => d.Donor).ThenInclude(dn => dn.User)
            .Include(d => d.Location)
            .FirstOrDefaultAsync(d => d.DonationId == donationId, cancellationToken);

    public async Task<IReadOnlyList<Donation>> GetByDonorIdAsync(
        Guid donorId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Donations
            .Where(d => d.DonorId == donorId)
            .OrderByDescending(d => d.PreparedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountByDonorIdAsync(Guid donorId, CancellationToken cancellationToken = default) =>
        _dbContext.Donations.CountAsync(d => d.DonorId == donorId, cancellationToken);

    public async Task<IReadOnlyList<Donation>> GetDiscoverableAsync(
        string? category,
        string? dietType,
        decimal? minRemainingQuantity,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Donations
            .Include(d => d.Donor).ThenInclude(dn => dn.User)
            .Include(d => d.Location)
            .Where(d => (d.Status == DonationStatus.Available || d.Status == DonationStatus.PartiallyReserved)
                     && d.PickupDeadline > utcNow
                     && d.SafeUntil > utcNow
                     && d.Donor.VerificationStatus == VerificationStatus.Approved
                     && d.Donor.User.AccountStatus == AccountStatus.Active);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(d => d.Category == category.Trim());

        if (!string.IsNullOrWhiteSpace(dietType))
            query = query.Where(d => d.DietType == dietType.Trim());

        if (minRemainingQuantity.HasValue)
            query = query.Where(d => d.Quantity >= minRemainingQuantity.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Donation>> GetExpirableAsync(
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Donations
            .Include(d => d.Donor)
            .Where(d => (d.Status == DonationStatus.Available
                      || d.Status == DonationStatus.PartiallyReserved
                      || d.Status == DonationStatus.FullyReserved
                      || d.Status == DonationStatus.AwaitingPickup
                      || d.Status == DonationStatus.Paused)
                     && (d.PickupDeadline <= utcNow || d.SafeUntil <= utcNow))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Donation>> GetForReportAsync(
        Guid? donorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Donations.AsQueryable();

        if (donorId.HasValue)
            query = query.Where(d => d.DonorId == donorId.Value);
        if (from.HasValue)
            query = query.Where(d => d.PreparedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(d => d.PreparedAt <= to.Value);

        return await query.OrderByDescending(d => d.PreparedAt).ToListAsync(cancellationToken);
    }

    public Task AddAsync(Donation donation, CancellationToken cancellationToken = default) =>
        _dbContext.Donations.AddAsync(donation, cancellationToken).AsTask();

    public void Remove(Donation donation) => _dbContext.Donations.Remove(donation);
}

public sealed class DonationRequestRepository : IDonationRequestRepository
{
    private readonly ApplicationDbContext _dbContext;

    public DonationRequestRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<DonationRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        _dbContext.DonationRequests.FirstOrDefaultAsync(r => r.RequestId == requestId, cancellationToken);

    public Task<DonationRequest?> GetByIdWithDetailsAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        _dbContext.DonationRequests
            .Include(r => r.Donation).ThenInclude(d => d.Donor)
            .Include(r => r.RecipientOrganization)
            .FirstOrDefaultAsync(r => r.RequestId == requestId, cancellationToken);

    public async Task<decimal> GetActiveReservedQuantityAsync(Guid donationId, CancellationToken cancellationToken = default)
    {
        var reserved = await _dbContext.DonationRequests
            .Where(r => r.DonationId == donationId
                     && (r.Status == DonationRequestStatus.Accepted
                      || r.Status == DonationRequestStatus.PartiallyAccepted
                      || r.Status == DonationRequestStatus.AwaitingPickup))
            .SumAsync(r => r.ApprovedQuantity ?? 0m, cancellationToken);

        return reserved;
    }

    public async Task<IReadOnlyList<DonationRequest>> GetByDonationIdAsync(
        Guid donationId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationRequests
            .Include(r => r.RecipientOrganization)
            .Where(r => r.DonationId == donationId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        _dbContext.DonationRequests.CountAsync(r => r.DonationId == donationId, cancellationToken);

    public async Task<IReadOnlyList<DonationRequest>> GetByRecipientIdAsync(
        Guid recipientId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationRequests
            .Include(r => r.Donation)
            .Where(r => r.RecipientId == recipientId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountByRecipientIdAsync(Guid recipientId, CancellationToken cancellationToken = default) =>
        _dbContext.DonationRequests.CountAsync(r => r.RecipientId == recipientId, cancellationToken);

    public async Task<IReadOnlyList<DonationRequest>> GetActiveByDonationIdAsync(
        Guid donationId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationRequests
            .Include(r => r.RecipientOrganization)
            .Where(r => r.DonationId == donationId
                     && (r.Status == DonationRequestStatus.Pending
                      || r.Status == DonationRequestStatus.Accepted
                      || r.Status == DonationRequestStatus.PartiallyAccepted
                      || r.Status == DonationRequestStatus.AwaitingPickup))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DonationRequest>> GetPendingExpiredAsync(
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationRequests
            .Include(r => r.Donation)
            .Include(r => r.RecipientOrganization)
            .Where(r => r.Status == DonationRequestStatus.Pending
                     && (r.Donation.PickupDeadline <= utcNow || r.Donation.SafeUntil <= utcNow))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DonationRequest>> GetUpcomingPickupsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationRequests
            .Include(r => r.Donation)
            .Include(r => r.RecipientOrganization)
            .Where(r => (r.Status == DonationRequestStatus.Accepted
                      || r.Status == DonationRequestStatus.PartiallyAccepted
                      || r.Status == DonationRequestStatus.AwaitingPickup)
                     && r.Donation.PickupDeadline > from
                     && r.Donation.PickupDeadline <= to)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DonationRequest>> GetCompletedForImpactAsync(
        Guid? donorId,
        Guid? recipientId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.DonationRequests
            .Include(r => r.Donation)
            .Where(r => r.Status == DonationRequestStatus.Completed && r.ActualQuantity != null);

        if (donorId.HasValue)
            query = query.Where(r => r.Donation.DonorId == donorId.Value);
        if (recipientId.HasValue)
            query = query.Where(r => r.RecipientId == recipientId.Value);
        if (from.HasValue)
            query = query.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.CreatedAt <= to.Value);

        return await query.ToListAsync(cancellationToken);
    }

    public Task AddAsync(DonationRequest request, CancellationToken cancellationToken = default) =>
        _dbContext.DonationRequests.AddAsync(request, cancellationToken).AsTask();
}

public sealed class PickupRepository : IPickupRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PickupRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<Pickup?> GetByRequestIdAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        _dbContext.Pickups.FirstOrDefaultAsync(p => p.RequestId == requestId, cancellationToken);

    public Task AddAsync(Pickup pickup, CancellationToken cancellationToken = default) =>
        _dbContext.Pickups.AddAsync(pickup, cancellationToken).AsTask();
}

public sealed class NotificationRepository : INotificationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public NotificationRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<Notification?> GetByIdAsync(Guid notificationId, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.FirstOrDefaultAsync(n => n.NotificationId == notificationId, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.CountAsync(n => n.UserId == userId, cancellationToken);

    public Task<bool> ExistsReminderForRequestAsync(
        Guid userId,
        string markerText,
        CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.AnyAsync(
            n => n.UserId == userId && n.Type == NotificationType.PickupReminder && n.Message.Contains(markerText),
            cancellationToken);

    public Task AddAsync(Notification notification, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.AddAsync(notification, cancellationToken).AsTask();
}

public sealed class FoodSafetyPolicyRepository : IFoodSafetyPolicyRepository
{
    private readonly ApplicationDbContext _dbContext;

    public FoodSafetyPolicyRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<FoodSafetyPolicy?> GetActivePolicyForCategoryAsync(
        string foodCategory,
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken = default) =>
        _dbContext.FoodSafetyPolicies
            .Where(p => p.FoodCategory == foodCategory && p.IsActive && p.EffectiveFrom <= asOfUtc)
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddAsync(FoodSafetyPolicy policy, CancellationToken cancellationToken = default) =>
        _dbContext.FoodSafetyPolicies.AddAsync(policy, cancellationToken).AsTask();
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AuditLogRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default) =>
        _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken).AsTask();
}
