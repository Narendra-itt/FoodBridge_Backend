using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(UserRole? role, AccountStatus? status, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountAllAsync(UserRole? role, AccountStatus? status, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
}

public interface IDonorRepository
{
    Task<Donor?> GetByIdAsync(Guid donorId, CancellationToken cancellationToken = default);
    Task<Donor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donor>> GetPendingVerificationAsync(int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donor>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Donor donor, CancellationToken cancellationToken = default);
}

public interface IRecipientRepository
{
    Task<RecipientOrganization?> GetByIdAsync(Guid recipientId, CancellationToken cancellationToken = default);
    Task<RecipientOrganization?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RecipientOrganization>> GetPendingVerificationAsync(int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RecipientOrganization>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default);
    Task AddAsync(RecipientOrganization recipient, CancellationToken cancellationToken = default);
}

public interface ILocationRepository
{
    Task<Location?> GetByIdAsync(Guid locationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Location>> GetByOwnerAsync(LocationOwnerType ownerType, Guid ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(Location location, CancellationToken cancellationToken = default);
}

public interface IEmailOtpRepository
{
    Task<EmailOtp?> GetLatestValidAsync(string email, string purpose, DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task<bool> HasVerifiedOtpAsync(string email, string purpose, DateTimeOffset sinceUtc, CancellationToken cancellationToken = default);
    Task AddAsync(EmailOtp otp, CancellationToken cancellationToken = default);
}
