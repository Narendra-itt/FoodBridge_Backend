using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _dbContext;

    public UserRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken);

    public async Task<IReadOnlyList<User>> GetAllAsync(
        UserRole? role,
        AccountStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users.AsNoTracking().AsQueryable();
        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);
        if (status.HasValue)
            query = query.Where(u => u.AccountStatus == status.Value);

        return await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAllAsync(
        UserRole? role,
        AccountStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users.AsQueryable();
        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);
        if (status.HasValue)
            query = query.Where(u => u.AccountStatus == status.Value);

        return query.CountAsync(cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _dbContext;

    public RefreshTokenRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default) =>
        await _dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > utcNow)
            .ToListAsync(cancellationToken);

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default) =>
        _dbContext.RefreshTokens.AddAsync(refreshToken, cancellationToken).AsTask();
}

public sealed class DonorRepository : IDonorRepository
{
    private readonly ApplicationDbContext _dbContext;

    public DonorRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<Donor?> GetByIdAsync(Guid donorId, CancellationToken cancellationToken = default) =>
        _dbContext.Donors.Include(d => d.User).FirstOrDefaultAsync(d => d.DonorId == donorId, cancellationToken);

    public Task<Donor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Donors.FirstOrDefaultAsync(d => d.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Donor>> GetPendingVerificationAsync(
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Donors
            .Where(d => d.VerificationStatus == VerificationStatus.Pending)
            .OrderBy(d => d.BusinessName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Donors.CountAsync(d => d.VerificationStatus == VerificationStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<Donor>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Donors
            .Include(d => d.User)
            .Where(d => d.VerificationStatus == VerificationStatus.Approved && d.User.AccountStatus == AccountStatus.Active)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Donor donor, CancellationToken cancellationToken = default) =>
        _dbContext.Donors.AddAsync(donor, cancellationToken).AsTask();
}

public sealed class RecipientRepository : IRecipientRepository
{
    private readonly ApplicationDbContext _dbContext;

    public RecipientRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<RecipientOrganization?> GetByIdAsync(Guid recipientId, CancellationToken cancellationToken = default) =>
        _dbContext.RecipientOrganizations.Include(r => r.User).FirstOrDefaultAsync(r => r.RecipientId == recipientId, cancellationToken);

    public Task<RecipientOrganization?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.RecipientOrganizations.FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<RecipientOrganization>> GetPendingVerificationAsync(
        int skip,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.RecipientOrganizations
            .Where(r => r.VerificationStatus == VerificationStatus.Pending)
            .OrderBy(r => r.OrganizationName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default) =>
        _dbContext.RecipientOrganizations.CountAsync(r => r.VerificationStatus == VerificationStatus.Pending, cancellationToken);

    public async Task<IReadOnlyList<RecipientOrganization>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.RecipientOrganizations
            .Include(r => r.User)
            .Where(r => r.VerificationStatus == VerificationStatus.Approved && r.User.AccountStatus == AccountStatus.Active)
            .ToListAsync(cancellationToken);

    public Task AddAsync(RecipientOrganization recipient, CancellationToken cancellationToken = default) =>
        _dbContext.RecipientOrganizations.AddAsync(recipient, cancellationToken).AsTask();
}

public sealed class LocationRepository : ILocationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public LocationRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<Location?> GetByIdAsync(Guid locationId, CancellationToken cancellationToken = default) =>
        _dbContext.Locations.FirstOrDefaultAsync(l => l.LocationId == locationId, cancellationToken);

    public async Task<IReadOnlyList<Location>> GetByOwnerAsync(
        LocationOwnerType ownerType,
        Guid ownerId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Locations
            .Where(l => l.OwnerType == ownerType && l.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Location location, CancellationToken cancellationToken = default) =>
        _dbContext.Locations.AddAsync(location, cancellationToken).AsTask();
}

public sealed class EmailOtpRepository : IEmailOtpRepository
{
    private readonly ApplicationDbContext _dbContext;

    public EmailOtpRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<EmailOtp?> GetLatestValidAsync(
        string email,
        string purpose,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return _dbContext.EmailOtps
            .Where(o => o.Email == normalized && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > utcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasVerifiedOtpAsync(
        string email,
        string purpose,
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return _dbContext.EmailOtps
            .AnyAsync(o => o.Email == normalized && o.Purpose == purpose && o.IsUsed && o.CreatedAt >= sinceUtc, cancellationToken);
    }

    public Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default) =>
        _dbContext.EmailOtps.AddAsync(otp, cancellationToken).AsTask();
}
