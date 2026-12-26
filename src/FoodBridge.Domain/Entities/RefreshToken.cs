namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a hashed refresh token issued to a user for session renewal and revocation.
/// </summary>
public class RefreshToken
{
    protected RefreshToken()
    {
        TokenHash = string.Empty;
    }

    public RefreshToken(
        Guid refreshTokenId,
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        if (refreshTokenId == Guid.Empty)
            throw new ArgumentException("Refresh token ID cannot be empty.", nameof(refreshTokenId));
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("Token hash is required.", nameof(tokenHash));
        if (expiresAt <= createdAt)
            throw new ArgumentException("Expiration must be after creation time.", nameof(expiresAt));

        RefreshTokenId = refreshTokenId;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
    }

    public Guid RefreshTokenId { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsActive(DateTimeOffset utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    public void Revoke(DateTimeOffset revokedAt)
    {
        if (RevokedAt is not null)
            return;

        RevokedAt = revokedAt;
    }
}
