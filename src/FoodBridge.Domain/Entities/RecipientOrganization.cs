using FoodBridge.Domain.Enums;

namespace FoodBridge.Domain.Entities;

/// <summary>
/// Represents a recipient organization profile (NGO, orphanage, shelter, or community organization).
/// </summary>
public class RecipientOrganization
{
    private readonly List<DonationRequest> _donationRequests = [];

    protected RecipientOrganization()
    {
        OrganizationName = string.Empty;
    }

    public RecipientOrganization(
        Guid recipientId,
        Guid userId,
        string organizationName,
        int capacity,
        decimal serviceRadiusKm,
        VerificationStatus verificationStatus = VerificationStatus.Pending,
        decimal? reliabilityScore = null)
    {
        if (recipientId == Guid.Empty)
            throw new ArgumentException("Recipient ID cannot be empty.", nameof(recipientId));
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(organizationName))
            throw new ArgumentException("Organization name is required.", nameof(organizationName));
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
        if (serviceRadiusKm <= 0)
            throw new ArgumentOutOfRangeException(nameof(serviceRadiusKm), "Service radius must be greater than zero.");

        RecipientId = recipientId;
        UserId = userId;
        OrganizationName = organizationName.Trim();
        Capacity = capacity;
        ServiceRadiusKm = serviceRadiusKm;
        VerificationStatus = verificationStatus;
        ReliabilityScore = reliabilityScore;
    }

    public Guid RecipientId { get; private set; }
    public Guid UserId { get; private set; }
    public string OrganizationName { get; private set; }
    public int Capacity { get; private set; }
    public decimal ServiceRadiusKm { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public decimal? ReliabilityScore { get; private set; }

    public User User { get; private set; } = null!;
    public IReadOnlyCollection<DonationRequest> DonationRequests => _donationRequests.AsReadOnly();
}
