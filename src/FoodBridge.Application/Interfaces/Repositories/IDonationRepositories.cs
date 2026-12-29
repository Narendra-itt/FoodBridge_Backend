using FoodBridge.Domain.Entities;

namespace FoodBridge.Application.Interfaces.Repositories;

public interface IDonationRepository
{
    Task<Donation?> GetByIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<Donation?> GetByIdWithDetailsAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donation>> GetByDonorIdAsync(Guid donorId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByDonorIdAsync(Guid donorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donation>> GetDiscoverableAsync(
        string? category,
        string? dietType,
        decimal? minRemainingQuantity,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donation>> GetExpirableAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donation>> GetForReportAsync(Guid? donorId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Donation>> GetAllAsync(FoodBridge.Domain.Enums.DonationStatus? status, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountAllAsync(FoodBridge.Domain.Enums.DonationStatus? status, CancellationToken cancellationToken = default);
    Task AddAsync(Donation donation, CancellationToken cancellationToken = default);
    void Remove(Donation donation);
}

public interface IDonationRequestRepository
{
    Task<DonationRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<DonationRequest?> GetByIdWithDetailsAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<decimal> GetActiveReservedQuantityAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetByDonationIdAsync(Guid donationId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetByRecipientIdAsync(Guid recipientId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByRecipientIdAsync(Guid recipientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetActiveByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetPendingExpiredAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetUpcomingPickupsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationRequest>> GetCompletedForImpactAsync(Guid? donorId, Guid? recipientId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default);
    Task AddAsync(DonationRequest request, CancellationToken cancellationToken = default);
}

public interface IPickupRepository
{
    Task<Pickup?> GetByRequestIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task AddAsync(Pickup pickup, CancellationToken cancellationToken = default);
}

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsReminderForRequestAsync(Guid userId, string markerText, CancellationToken cancellationToken = default);
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);
}

public interface IFoodSafetyPolicyRepository
{
    Task<FoodSafetyPolicy?> GetActivePolicyForCategoryAsync(string foodCategory, DateTimeOffset asOfUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FoodSafetyPolicy>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<FoodSafetyPolicy?> GetByIdAsync(Guid policyId, CancellationToken cancellationToken = default);
    Task AddAsync(FoodSafetyPolicy policy, CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLog>> GetPagedAsync(string? entityType, Guid? actorUserId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string? entityType, Guid? actorUserId, CancellationToken cancellationToken = default);
}

public interface IComplaintRepository
{
    Task<Complaint?> GetByIdWithDetailsAsync(Guid complaintId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Complaint>> GetByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Complaint>> GetAllAsync(FoodBridge.Domain.Enums.ComplaintStatus? status, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountAllAsync(FoodBridge.Domain.Enums.ComplaintStatus? status, CancellationToken cancellationToken = default);
    Task AddAsync(Complaint complaint, CancellationToken cancellationToken = default);
}

public interface IFeedbackRepository
{
    Task<bool> ExistsForRequestAndReviewerAsync(Guid requestId, Guid reviewerUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Feedback>> GetByRequestIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task AddAsync(Feedback feedback, CancellationToken cancellationToken = default);
}
