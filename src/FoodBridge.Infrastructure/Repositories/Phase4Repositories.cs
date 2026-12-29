using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Infrastructure.Repositories;

public sealed class WaitlistRepository : IWaitlistRepository
{
    private readonly ApplicationDbContext _dbContext;

    public WaitlistRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<WaitlistEntry?> GetActiveEntryAsync(
        Guid donationId,
        Guid recipientId,
        CancellationToken cancellationToken = default) =>
        _dbContext.WaitlistEntries.FirstOrDefaultAsync(
            w => w.DonationId == donationId
              && w.RecipientId == recipientId
              && (w.Status == WaitlistStatus.Waiting || w.Status == WaitlistStatus.Offered),
            cancellationToken);

    public async Task<IReadOnlyList<WaitlistEntry>> GetWaitingQueueAsync(
        Guid donationId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.WaitlistEntries
            .Include(w => w.RecipientOrganization)
            .Where(w => w.DonationId == donationId && w.Status == WaitlistStatus.Waiting)
            .OrderBy(w => w.QueuePosition)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WaitlistEntry>> GetActiveOffersByDonationIdAsync(
        Guid donationId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default) =>
        await _dbContext.WaitlistEntries
            .Where(w => w.DonationId == donationId
                     && w.Status == WaitlistStatus.Offered
                     && (!w.OfferExpiresAt.HasValue || w.OfferExpiresAt.Value > utcNow))
            .OrderBy(w => w.QueuePosition)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WaitlistEntry>> GetByDonationIdAsync(
        Guid donationId,
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.WaitlistEntries
            .AsNoTracking()
            .Include(w => w.RecipientOrganization)
            .Where(w => w.DonationId == donationId)
            .OrderBy(w => w.QueuePosition)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) =>
        _dbContext.WaitlistEntries.CountAsync(w => w.DonationId == donationId, cancellationToken);

    public async Task<int> GetMaxQueuePositionAsync(Guid donationId, CancellationToken cancellationToken = default)
    {
        var max = await _dbContext.WaitlistEntries
            .Where(w => w.DonationId == donationId)
            .MaxAsync(w => (int?)w.QueuePosition, cancellationToken);
        return max ?? 0;
    }

    public async Task<IReadOnlyList<WaitlistEntry>> GetActiveForExpiredDonationsAsync(
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default) =>
        await _dbContext.WaitlistEntries
            .Include(w => w.Donation)
            .Where(w => (w.Status == WaitlistStatus.Waiting || w.Status == WaitlistStatus.Offered)
                     && (w.Donation.Status == DonationStatus.Expired
                      || w.Donation.PickupDeadline <= utcNow
                      || w.Donation.SafeUntil <= utcNow))
            .ToListAsync(cancellationToken);

    public Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default) =>
        _dbContext.WaitlistEntries.AddAsync(entry, cancellationToken).AsTask();
}

public sealed class MatchingConfigurationRepository : IMatchingConfigurationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public MatchingConfigurationRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<MatchingConfiguration?> GetActiveConfigurationAsync(CancellationToken cancellationToken = default) =>
        _dbContext.MatchingConfigurations
            .AsNoTracking()
            .Where(m => m.IsActive)
            .OrderByDescending(m => m.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);
}

public sealed class DonationImageRepository : IDonationImageRepository
{
    private readonly ApplicationDbContext _dbContext;

    public DonationImageRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<DonationImage?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken = default) =>
        _dbContext.DonationImages.AsNoTracking().FirstOrDefaultAsync(i => i.ImageId == imageId, cancellationToken);

    public async Task<IReadOnlyList<DonationImage>> GetByDonationIdAsync(
        Guid donationId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.DonationImages
            .AsNoTracking()
            .Where(i => i.DonationId == donationId)
            .OrderByDescending(i => i.UploadedAt)
            .ToListAsync(cancellationToken);

    public Task AddAsync(DonationImage image, CancellationToken cancellationToken = default) =>
        _dbContext.DonationImages.AddAsync(image, cancellationToken).AsTask();

    public void Remove(DonationImage image) => _dbContext.DonationImages.Remove(image);
}
