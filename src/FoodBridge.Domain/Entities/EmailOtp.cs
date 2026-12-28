namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a short-lived one-time passcode sent to an email address for verification.
/// </summary>
public class EmailOtp
{
    protected EmailOtp()
    {
        Email = string.Empty;
        CodeHash = string.Empty;
        Purpose = string.Empty;
    }

    public EmailOtp(
        Guid emailOtpId,
        string email,
        string codeHash,
        string purpose,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt)
    {
        if (emailOtpId == Guid.Empty)
            throw new ArgumentException("EmailOtp ID cannot be empty.", nameof(emailOtpId));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(codeHash))
            throw new ArgumentException("CodeHash is required.", nameof(codeHash));

        EmailOtpId = emailOtpId;
        Email = email.Trim().ToLowerInvariant();
        CodeHash = codeHash;
        Purpose = string.IsNullOrWhiteSpace(purpose) ? "Registration" : purpose.Trim();
        ExpiresAt = expiresAt;
        IsUsed = false;
        CreatedAt = createdAt;
    }

    public Guid EmailOtpId { get; private set; }
    public string Email { get; private set; }
    public string CodeHash { get; private set; }
    public string Purpose { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsValid(DateTimeOffset utcNow) => !IsUsed && ExpiresAt > utcNow;

    public void MarkUsed() => IsUsed = true;
}
