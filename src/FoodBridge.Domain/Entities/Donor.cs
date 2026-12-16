using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a food donor profile (restaurant, hotel, caterer, bakery, or event organizer).
/// </summary>
public class Donor
{
    private readonly List<Donation> _donations = [];

    protected Donor()
    {
        BusinessName = string.Empty;
    }

    public Donor(
        Guid donorId,
        Guid userId,
        string businessName,
        VerificationStatus verificationStatus = VerificationStatus.Pending)
    {
        if (donorId == Guid.Empty)
            throw new ArgumentException("Donor ID cannot be empty.", nameof(donorId));
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(businessName))
            throw new ArgumentException("Business name is required.", nameof(businessName));

        DonorId = donorId;
        UserId = userId;
        BusinessName = businessName.Trim();
        VerificationStatus = verificationStatus;
    }

    public Guid DonorId { get; private set; }
    public Guid UserId { get; private set; }
    public string BusinessName { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }

    public User User { get; private set; } = null!;
    public IReadOnlyCollection<Donation> Donations => _donations.AsReadOnly();
}
