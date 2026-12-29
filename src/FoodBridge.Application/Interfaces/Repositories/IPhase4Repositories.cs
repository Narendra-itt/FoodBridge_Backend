using FoodBridge.Domain.Entities;

namespace FoodBridge.Application.Interfaces.Repositories;

public interface IWaitlistRepository
{
    Task<WaitlistEntry?> GetActiveEntryAsync(Guid donationId, Guid recipientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WaitlistEntry>> GetWaitingQueueAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WaitlistEntry>> GetActiveOffersByDonationIdAsync(Guid donationId, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WaitlistEntry>> GetByDonationIdAsync(Guid donationId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<int> GetMaxQueuePositionAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WaitlistEntry>> GetActiveForExpiredDonationsAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default);
}

public interface IMatchingConfigurationRepository
{
    Task<MatchingConfiguration?> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}

public interface IDonationImageRepository
{
    Task<DonationImage?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationImage>> GetByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task AddAsync(DonationImage image, CancellationToken cancellationToken = default);
    void Remove(DonationImage image);
}
