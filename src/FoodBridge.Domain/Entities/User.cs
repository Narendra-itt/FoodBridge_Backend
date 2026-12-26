using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a platform user account across donor, recipient, admin, or volunteer roles.
/// </summary>
public class User
{
    private readonly List<Notification> _notifications = [];
    private readonly List<AuditLog> _auditLogs = [];
    private readonly List<RefreshToken> _refreshTokens = [];

    protected User()
    {
        Name = string.Empty;
        Email = string.Empty;
        PasswordHash = string.Empty;
    }

    public User(
        Guid userId,
        string name,
        string email,
        string passwordHash,
        UserRole role,
        AccountStatus accountStatus,
        DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        UserId = userId;
        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role;
        AccountStatus = accountStatus;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public AccountStatus AccountStatus { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Donor? Donor { get; private set; }
    public RecipientOrganization? RecipientOrganization { get; private set; }
    public IReadOnlyCollection<Notification> Notifications => _notifications.AsReadOnly();
    public IReadOnlyCollection<AuditLog> AuditLogs => _auditLogs.AsReadOnly();
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public void UpdateProfile(string name, DateTimeOffset updatedAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));

        Name = name.Trim();
        UpdatedAt = updatedAt;
    }

    public void Activate(DateTimeOffset updatedAt)
    {
        AccountStatus = AccountStatus.Active;
        UpdatedAt = updatedAt;
    }

    public void Reject(DateTimeOffset updatedAt)
    {
        AccountStatus = AccountStatus.Rejected;
        UpdatedAt = updatedAt;
    }

    public void Suspend(DateTimeOffset updatedAt)
    {
        AccountStatus = AccountStatus.Suspended;
        UpdatedAt = updatedAt;
    }

    public void Reactivate(DateTimeOffset updatedAt)
    {
        if (AccountStatus != AccountStatus.Suspended)
            throw new InvalidOperationException("Only suspended accounts can be reactivated.");

        AccountStatus = AccountStatus.Active;
        UpdatedAt = updatedAt;
    }
}
