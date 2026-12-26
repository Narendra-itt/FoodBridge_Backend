using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Waitlists;

public sealed class WaitlistService : IWaitlistService
{
    private static readonly TimeSpan OfferResponseWindow = TimeSpan.FromMinutes(15);

    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly IWaitlistRepository _waitlistRepository;
    private readonly INotificationService _notificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public WaitlistService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        IDonationRepository donationRepository,
        IDonationRequestRepository requestRepository,
        IWaitlistRepository waitlistRepository,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
        _waitlistRepository = waitlistRepository;
        _notificationService = notificationService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<WaitlistEntryDto> JoinAsync(
        Guid userId,
        Guid donationId,
        JoinWaitlistRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestedQuantity <= 0)
            throw new ValidationException("Requested quantity must be greater than zero.");

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);
        if (user.Role != UserRole.RecipientOrganization || user.AccountStatus != AccountStatus.Active)
            throw new ForbiddenException("Only Active recipient organizations can join a waitlist.");

        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);
        if (recipient.VerificationStatus != VerificationStatus.Approved)
            throw new ForbiddenException("Your organization must be verified before joining a waitlist.");

        WaitlistEntry? entry = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var donation = await _donationRepository.GetByIdAsync(donationId, ct)
                ?? throw new NotFoundException("Donation", donationId);

            var utcNow = _dateTimeProvider.UtcNow;
            if (utcNow >= donation.EffectiveExpiry || donation.Status == DonationStatus.Expired)
                throw new ConflictException("Cannot join waitlist for an expired donation.");
            if (donation.Status is DonationStatus.Cancelled or DonationStatus.Closed or DonationStatus.Completed)
                throw new ConflictException($"Cannot join waitlist for a donation in '{donation.Status}' status.");

            var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, ct);
            if (donation.Quantity - reserved > 0 && donation.Status != DonationStatus.FullyReserved)
                throw new ConflictException("Quantity is still available on this donation. Submit a request directly instead.");

            var existing = await _waitlistRepository.GetActiveEntryAsync(donationId, recipient.RecipientId, ct);
            if (existing is not null)
                throw new ConflictException("Your organization is already on the waitlist for this donation.");

            var nextPos = await _waitlistRepository.GetMaxQueuePositionAsync(donationId, ct) + 1;
            entry = new WaitlistEntry(
                Guid.NewGuid(),
                donationId,
                recipient.RecipientId,
                request.RequestedQuantity,
                nextPos,
                utcNow);

            await _waitlistRepository.AddAsync(entry, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return MapToDto(entry!, recipient.OrganizationName);
    }

    public async Task LeaveAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var entry = await _waitlistRepository.GetActiveEntryAsync(donationId, recipient.RecipientId, cancellationToken)
            ?? throw new NotFoundException("WaitlistEntry", donationId);

        entry.Cancel();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<WaitlistEntryDto> GetMyEntryAsync(
        Guid userId,
        Guid donationId,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var entry = await _waitlistRepository.GetActiveEntryAsync(donationId, recipient.RecipientId, cancellationToken)
            ?? throw new NotFoundException("WaitlistEntry", donationId);

        return MapToDto(entry, recipient.OrganizationName);
    }

    public async Task<PagedResult<WaitlistEntryDto>> GetForDonationAsync(
        Guid userId,
        Guid donationId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);
        var donation = await _donationRepository.GetByIdAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        if (donation.DonorId != donor.DonorId)
            throw new ForbiddenException("You do not own this donation.");

        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var entries = await _waitlistRepository.GetByDonationIdAsync(donationId, (page - 1) * size, size, cancellationToken);
        var total = await _waitlistRepository.CountByDonationIdAsync(donationId, cancellationToken);

        var items = entries.Select(e => MapToDto(e, e.RecipientOrganization?.OrganizationName ?? string.Empty)).ToList();
        return new PagedResult<WaitlistEntryDto>(items, total, page, size);
    }

    public async Task NotifyNextEligibleAsync(
        Guid donationId,
        decimal releasedQuantity,
        CancellationToken cancellationToken = default)
    {
        if (releasedQuantity <= 0)
            return;

        var donation = await _donationRepository.GetByIdAsync(donationId, cancellationToken);
        var utcNow = _dateTimeProvider.UtcNow;
        if (donation is null || utcNow >= donation.EffectiveExpiry || donation.Status == DonationStatus.Expired)
            return;

        var queue = await _waitlistRepository.GetWaitingQueueAsync(donationId, cancellationToken);
        if (queue.Count == 0)
            return;

        var next = queue.FirstOrDefault(e => e.RequestedQuantity <= releasedQuantity) ?? queue[0];
        var offerExpiresAt = utcNow.Add(OfferResponseWindow);
        next.MarkOffered(offerExpiresAt);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (next.RecipientOrganization is not null)
        {
            await _notificationService.SendAsync(new NotificationMessage(
                next.RecipientOrganization.UserId,
                NotificationType.WaitlistOffer,
                $"Quantity ({releasedQuantity} {donation.Unit}) became available for '{donation.FoodName}'. Submit your request before {offerExpiresAt:O}."),
                cancellationToken);
        }
    }

    private static WaitlistEntryDto MapToDto(WaitlistEntry entry, string organizationName) =>
        new(
            entry.WaitlistEntryId,
            entry.DonationId,
            entry.RecipientId,
            organizationName,
            entry.RequestedQuantity,
            entry.QueuePosition,
            entry.Status,
            entry.OfferExpiresAt,
            entry.CreatedAt);
}
