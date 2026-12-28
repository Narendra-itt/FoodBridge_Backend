using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Admin;

public sealed class AdminService : IAdminService
{
    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository? _requestRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IFoodSafetyPolicyRepository _policyRepository;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        IDonationRepository donationRepository,
        IAuditLogRepository auditLogRepository,
        IFoodSafetyPolicyRepository policyRepository,
        INotificationService notificationService,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IDonationRequestRepository? requestRepository = null)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
        _auditLogRepository = auditLogRepository;
        _policyRepository = policyRepository;
        _notificationService = notificationService;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<PendingVerificationDto>> GetPendingVerificationsAsync(
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var skip = (page - 1) * size;

        var pendingDonors = await _donorRepository.GetPendingVerificationAsync(0, int.MaxValue, cancellationToken);
        var pendingRecipients = await _recipientRepository.GetPendingVerificationAsync(0, int.MaxValue, cancellationToken);

        var combined = pendingDonors
            .Select(d => new PendingVerificationDto(d.DonorId, d.UserId, UserRole.Donor, d.BusinessName, d.VerificationStatus))
            .Concat(pendingRecipients.Select(r => new PendingVerificationDto(r.RecipientId, r.UserId, UserRole.RecipientOrganization, r.OrganizationName, r.VerificationStatus)))
            .ToList();

        var items = combined.Skip(skip).Take(size).ToList();
        return new PagedResult<PendingVerificationDto>(items, combined.Count, page, size);
    }

    public async Task ApproveVerificationAsync(
        Guid adminUserId,
        Guid profileId,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;

        var donor = await _donorRepository.GetByIdAsync(profileId, cancellationToken);
        if (donor is not null)
        {
            var user = await _userRepository.GetByIdAsync(donor.UserId, cancellationToken)
                ?? throw new NotFoundException("User", donor.UserId);

            var before = new { donor.VerificationStatus, user.AccountStatus };
            donor.Approve();
            user.Activate(utcNow);

            await _auditService.LogAsync(adminUserId, "Donor", donor.DonorId, "VerificationApproved", before, new { donor.VerificationStatus, user.AccountStatus }, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendAsync(new NotificationMessage(
                user.UserId,
                NotificationType.AccountVerification,
                "Your donor account has been verified and activated."), cancellationToken);
            return;
        }

        var recipient = await _recipientRepository.GetByIdAsync(profileId, cancellationToken)
            ?? throw new NotFoundException("VerificationProfile", profileId);

        var recipientUser = await _userRepository.GetByIdAsync(recipient.UserId, cancellationToken)
            ?? throw new NotFoundException("User", recipient.UserId);

        var recipientBefore = new { recipient.VerificationStatus, recipientUser.AccountStatus };
        recipient.Approve();
        recipientUser.Activate(utcNow);

        await _auditService.LogAsync(adminUserId, "RecipientOrganization", recipient.RecipientId, "VerificationApproved", recipientBefore, new { recipient.VerificationStatus, recipientUser.AccountStatus }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            recipientUser.UserId,
            NotificationType.AccountVerification,
            "Your recipient organization account has been verified and activated."), cancellationToken);
    }

    public async Task RejectVerificationAsync(
        Guid adminUserId,
        Guid profileId,
        RejectVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ValidationException("Rejection reason is required.");

        var utcNow = _dateTimeProvider.UtcNow;

        var donor = await _donorRepository.GetByIdAsync(profileId, cancellationToken);
        if (donor is not null)
        {
            var user = await _userRepository.GetByIdAsync(donor.UserId, cancellationToken)
                ?? throw new NotFoundException("User", donor.UserId);

            var before = new { donor.VerificationStatus, user.AccountStatus };
            donor.Reject(request.Reason);
            user.Reject(utcNow);

            await _auditService.LogAsync(adminUserId, "Donor", donor.DonorId, "VerificationRejected", before, new { donor.VerificationStatus, donor.RejectionReason, user.AccountStatus }, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notificationService.SendAsync(new NotificationMessage(
                user.UserId,
                NotificationType.AccountVerification,
                $"Your donor verification was rejected: {donor.RejectionReason}"), cancellationToken);
            return;
        }

        var recipient = await _recipientRepository.GetByIdAsync(profileId, cancellationToken)
            ?? throw new NotFoundException("VerificationProfile", profileId);

        var recipientUser = await _userRepository.GetByIdAsync(recipient.UserId, cancellationToken)
            ?? throw new NotFoundException("User", recipient.UserId);

        var recipientBefore = new { recipient.VerificationStatus, recipientUser.AccountStatus };
        recipient.Reject(request.Reason);
        recipientUser.Reject(utcNow);

        await _auditService.LogAsync(adminUserId, "RecipientOrganization", recipient.RecipientId, "VerificationRejected", recipientBefore, new { recipient.VerificationStatus, recipient.RejectionReason, recipientUser.AccountStatus }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            recipientUser.UserId,
            NotificationType.AccountVerification,
            $"Your recipient organization verification was rejected: {recipient.RejectionReason}"), cancellationToken);
    }

    public async Task<AccountStatusChangeDto> SuspendUserAsync(
        Guid adminUserId,
        Guid targetUserId,
        SuspendUserRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(targetUserId, cancellationToken)
            ?? throw new NotFoundException("User", targetUserId);

        var cancelActiveListings = request?.CancelActiveListings ?? false;
        var before = new { user.AccountStatus };
        user.Suspend(_dateTimeProvider.UtcNow);

        var recipientNotifications = new List<(Guid UserId, string Message)>();
        if (user.Role == UserRole.Donor)
        {
            var donor = await _donorRepository.GetByUserIdAsync(user.UserId, cancellationToken);
            if (donor is not null)
            {
                var donations = await _donationRepository.GetByDonorIdAsync(donor.DonorId, 0, int.MaxValue, cancellationToken);
                var activeDonations = donations.Where(d => d.Status is DonationStatus.Draft
                    or DonationStatus.Available
                    or DonationStatus.PartiallyReserved
                    or DonationStatus.FullyReserved
                    or DonationStatus.Paused).ToList();

                foreach (var donation in activeDonations)
                {
                    if (_requestRepository is not null)
                    {
                        var requests = await _requestRepository.GetByDonationIdAsync(donation.DonationId, 0, int.MaxValue, cancellationToken);
                        foreach (var req in requests)
                        {
                            if (cancelActiveListings && (req.IsActiveReservation || req.Status == DonationRequestStatus.Pending))
                            {
                                req.Cancel();
                                recipientNotifications.Add((
                                    req.RecipientOrganization.UserId,
                                    $"Your request for '{donation.FoodName}' was cancelled because the donor account was suspended."));
                            }
                            else if (!cancelActiveListings && req.IsActiveReservation)
                            {
                                recipientNotifications.Add((
                                    req.RecipientOrganization.UserId,
                                    $"Donor for '{donation.FoodName}' was suspended. Your reservation remains active; you may cancel or contact support if needed."));
                            }
                        }
                    }

                    if (cancelActiveListings)
                    {
                        var dBefore = new { donation.Status };
                        donation.Cancel();
                        await _auditService.LogAsync(adminUserId, "Donation", donation.DonationId, "CancelledOnDonorSuspension", dBefore, new { donation.Status }, cancellationToken);
                    }
                }
            }
        }

        await _auditService.LogAsync(
            adminUserId,
            "User",
            user.UserId,
            "AccountSuspended",
            before,
            new { user.AccountStatus, CancelActiveListings = cancelActiveListings, request?.Reason },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            user.UserId,
            NotificationType.AccountStatusChanged,
            "Your account has been suspended by an administrator."), cancellationToken);

        foreach (var (recipientUserId, msg) in recipientNotifications)
        {
            await _notificationService.SendAsync(new NotificationMessage(
                recipientUserId,
                NotificationType.DonationCancelled,
                msg), cancellationToken);
        }

        return new AccountStatusChangeDto(user.UserId, user.AccountStatus);
    }

    public async Task<AccountStatusChangeDto> ReactivateUserAsync(
        Guid adminUserId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(targetUserId, cancellationToken)
            ?? throw new NotFoundException("User", targetUserId);

        var before = new { user.AccountStatus };
        user.Reactivate(_dateTimeProvider.UtcNow);

        await _auditService.LogAsync(adminUserId, "User", user.UserId, "AccountReactivated", before, new { user.AccountStatus }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            user.UserId,
            NotificationType.AccountStatusChanged,
            "Your account has been reactivated."), cancellationToken);

        return new AccountStatusChangeDto(user.UserId, user.AccountStatus);
    }

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(
        UserRole? role,
        AccountStatus? status,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await _userRepository.GetAllAsync(role, status, skip, paging.NormalizedPageSize, cancellationToken);
        var total = await _userRepository.CountAllAsync(role, status, cancellationToken);
        var dtos = items.Select(u => new AdminUserDto(u.UserId, u.Name, u.Email, u.Role, u.AccountStatus, u.CreatedAt, u.UpdatedAt)).ToList();
        return new PagedResult<AdminUserDto>(dtos, total, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    public async Task<PagedResult<AdminDonationDto>> GetDonationsAsync(
        DonationStatus? status,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await _donationRepository.GetAllAsync(status, skip, paging.NormalizedPageSize, cancellationToken);
        var total = await _donationRepository.CountAllAsync(status, cancellationToken);
        var dtos = items.Select(d => new AdminDonationDto(
            d.DonationId,
            d.DonorId,
            d.Donor?.BusinessName ?? string.Empty,
            d.FoodName,
            d.Category,
            d.DietType,
            d.Quantity,
            d.Unit,
            d.Status,
            d.PickupDeadline,
            d.SafeUntil)).ToList();
        return new PagedResult<AdminDonationDto>(dtos, total, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        string? entityType,
        Guid? actorUserId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await _auditLogRepository.GetPagedAsync(entityType, actorUserId, skip, paging.NormalizedPageSize, cancellationToken);
        var total = await _auditLogRepository.CountAsync(entityType, actorUserId, cancellationToken);
        var dtos = items.Select(a => new AuditLogDto(
            a.AuditLogId,
            a.ActorUserId,
            a.EntityType,
            a.EntityId,
            a.Action,
            a.BeforeJson,
            a.AfterJson,
            a.CreatedAt)).ToList();
        return new PagedResult<AuditLogDto>(dtos, total, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    public async Task<IReadOnlyList<FoodSafetyPolicyDto>> GetFoodSafetyPoliciesAsync(CancellationToken cancellationToken = default)
    {
        var items = await _policyRepository.GetAllAsync(cancellationToken);
        return items.Select(p => new FoodSafetyPolicyDto(p.PolicyId, p.FoodCategory, p.MaxHoldingHours, p.EffectiveFrom, p.IsActive)).ToList();
    }

    public async Task<FoodSafetyPolicyDto> UpdateFoodSafetyPolicyAsync(
        Guid adminUserId,
        Guid policyId,
        UpdateFoodSafetyPolicyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.MaxHoldingHours <= 0)
            throw new ValidationException("Max holding hours must be greater than zero.");

        var policy = await _policyRepository.GetByIdAsync(policyId, cancellationToken)
            ?? throw new NotFoundException("FoodSafetyPolicy", policyId);

        var before = new { policy.MaxHoldingHours, policy.IsActive };
        policy.Update(request.MaxHoldingHours, request.IsActive);

        await _auditService.LogAsync(
            adminUserId,
            "FoodSafetyPolicy",
            policy.PolicyId,
            "Updated",
            before,
            new { policy.MaxHoldingHours, policy.IsActive },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new FoodSafetyPolicyDto(policy.PolicyId, policy.FoodCategory, policy.MaxHoldingHours, policy.EffectiveFrom, policy.IsActive);
    }
}
