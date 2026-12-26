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
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public AdminService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        INotificationService notificationService,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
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
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(targetUserId, cancellationToken)
            ?? throw new NotFoundException("User", targetUserId);

        var before = new { user.AccountStatus };
        user.Suspend(_dateTimeProvider.UtcNow);

        await _auditService.LogAsync(adminUserId, "User", user.UserId, "AccountSuspended", before, new { user.AccountStatus }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            user.UserId,
            NotificationType.AccountStatusChanged,
            "Your account has been suspended by an administrator."), cancellationToken);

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
}
