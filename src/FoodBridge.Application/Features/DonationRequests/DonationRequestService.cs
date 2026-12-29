using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.Reliability;
using FoodBridge.Application.Features.Waitlists;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.DonationRequests;

public sealed class DonationRequestService : IDonationRequestService
{
    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly IPickupRepository _pickupRepository;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWaitlistService? _waitlistService;
    private readonly IReliabilityScoreService? _reliabilityScoreService;
    private readonly IWaitlistRepository? _waitlistRepository;

    public DonationRequestService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        IDonationRepository donationRepository,
        IDonationRequestRepository requestRepository,
        IPickupRepository pickupRepository,
        INotificationService notificationService,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IWaitlistService? waitlistService = null,
        IReliabilityScoreService? reliabilityScoreService = null,
        IWaitlistRepository? waitlistRepository = null)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
        _pickupRepository = pickupRepository;
        _notificationService = notificationService;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _waitlistService = waitlistService;
        _reliabilityScoreService = reliabilityScoreService;
        _waitlistRepository = waitlistRepository;
    }

    public async Task<DonationRequestDto> SubmitAsync(
        Guid userId,
        Guid donationId,
        SubmitDonationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestedQuantity <= 0)
            throw new ValidationException("Requested quantity must be greater than zero.");

        var recipient = await GetVerifiedActiveRecipientAsync(userId, cancellationToken);
        var donation = await _donationRepository.GetByIdWithDetailsAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        var utcNow = _dateTimeProvider.UtcNow;
        if (utcNow >= donation.EffectiveExpiry || donation.Status == DonationStatus.Expired)
            throw new ConflictException("This donation has expired and cannot accept requests.");
        if (donation.Status is not (DonationStatus.Available or DonationStatus.PartiallyReserved))
            throw new ConflictException($"Donation is '{donation.Status}' and is not accepting requests.");

        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);
        var remaining = donation.Quantity - reserved;
        if (request.RequestedQuantity > remaining)
            throw new ValidationException($"Requested quantity ({request.RequestedQuantity}) exceeds remaining available quantity ({remaining}).");

        if (_waitlistRepository is not null)
        {
            var activeOffers = await _waitlistRepository.GetActiveOffersByDonationIdAsync(donationId, utcNow, cancellationToken);
            var myOffer = activeOffers.FirstOrDefault(o => o.RecipientId == recipient.RecipientId);
            if (myOffer is not null)
            {
                myOffer.MarkAccepted();
            }
            else if (activeOffers.Count > 0)
            {
                var heldQuantity = activeOffers.Sum(o => Math.Min(o.RequestedQuantity, remaining));
                var unheldRemaining = Math.Max(0m, remaining - heldQuantity);
                if (request.RequestedQuantity > unheldRemaining)
                    throw new ConflictException("Remaining quantity is currently reserved for a waitlisted organization's active offer window.");
            }
        }

        var donationRequest = new DonationRequest(
            Guid.NewGuid(),
            donationId,
            recipient.RecipientId,
            request.RequestedQuantity,
            request.ExpectedArrivalAt?.ToUniversalTime(),
            utcNow);

        await _requestRepository.AddAsync(donationRequest, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            donation.Donor.UserId,
            NotificationType.RequestSubmitted,
            $"New request for {request.RequestedQuantity} {donation.Unit} of '{donation.FoodName}' from {recipient.OrganizationName}."),
            cancellationToken);

        return MapToDto(donationRequest, recipient.OrganizationName);
    }

    public async Task<PagedResult<DonationRequestDto>> GetMyRequestsAsync(
        Guid userId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var skip = (page - 1) * size;

        var requests = await _requestRepository.GetByRecipientIdAsync(recipient.RecipientId, skip, size, cancellationToken);
        var total = await _requestRepository.CountByRecipientIdAsync(recipient.RecipientId, cancellationToken);

        var items = requests.Select(r => MapToDto(r, recipient.OrganizationName)).ToList();
        return new PagedResult<DonationRequestDto>(items, total, page, size);
    }

    public async Task<PagedResult<DonationRequestDto>> GetRequestsForDonationAsync(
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
        var skip = (page - 1) * size;

        var requests = await _requestRepository.GetByDonationIdAsync(donationId, skip, size, cancellationToken);
        var total = await _requestRepository.CountByDonationIdAsync(donationId, cancellationToken);

        var items = requests.Select(r => MapToDto(r, r.RecipientOrganization?.OrganizationName ?? string.Empty)).ToList();
        return new PagedResult<DonationRequestDto>(items, total, page, size);
    }

    public async Task<DonationRequestDto> AcceptAsync(
        Guid userId,
        Guid requestId,
        AcceptDonationRequestDto? request,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        DonationRequest? donationRequest = null;
        Guid recipientUserId = Guid.Empty;
        string recipientName = string.Empty;
        string foodName = string.Empty;
        decimal approvedQty = 0m;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            var donation = await _donationRepository.GetByIdAsync(donationRequest.DonationId, ct)
                ?? throw new NotFoundException("Donation", donationRequest.DonationId);

            if (donation.DonorId != donor.DonorId)
                throw new ForbiddenException("You do not own the donation for this request.");

            var utcNow = _dateTimeProvider.UtcNow;
            if (utcNow >= donation.EffectiveExpiry || donation.Status == DonationStatus.Expired)
                throw new ConflictException("Cannot accept a request because the donation has expired.");
            if (donation.Status is not (DonationStatus.Available or DonationStatus.PartiallyReserved))
                throw new ConflictException($"Cannot allocate from a donation in '{donation.Status}' status.");

            approvedQty = request?.ApprovedQuantity ?? donationRequest.RequestedQuantity;
            if (approvedQty <= 0 || approvedQty > donationRequest.RequestedQuantity)
                throw new ValidationException("Approved quantity must be positive and cannot exceed requested quantity.");

            var activeReserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, ct);
            var remaining = donation.Quantity - activeReserved;
            if (approvedQty > remaining)
                throw new ConflictException($"Insufficient remaining quantity. Requested to approve: {approvedQty}, Remaining: {remaining}.");

            var before = new { donationRequest.Status, donationRequest.ApprovedQuantity, DonationStatus = donation.Status };

            donationRequest.Accept(approvedQty);
            donation.RecalculateAllocationStatus(activeReserved + approvedQty);

            var pickup = new Pickup(Guid.NewGuid(), donationRequest.RequestId);
            await _pickupRepository.AddAsync(pickup, ct);

            await _auditService.LogAsync(
                userId,
                "DonationRequest",
                donationRequest.RequestId,
                "RequestAccepted",
                before,
                new { donationRequest.Status, donationRequest.ApprovedQuantity, DonationStatus = donation.Status },
                ct);

            await _unitOfWork.SaveChangesAsync(ct);

            recipientUserId = donationRequest.RecipientOrganization.UserId;
            recipientName = donationRequest.RecipientOrganization.OrganizationName;
            foodName = donation.FoodName;
        }, cancellationToken);

        var notificationType = donationRequest!.Status == DonationRequestStatus.PartiallyAccepted
            ? NotificationType.RequestPartiallyAccepted
            : NotificationType.RequestAccepted;

        await _notificationService.SendAsync(new NotificationMessage(
            recipientUserId,
            notificationType,
            $"Your request for '{foodName}' was accepted for {approvedQty} units."),
            cancellationToken);

        return MapToDto(donationRequest, recipientName);
    }

    public async Task<DonationRequestDto> AdjustAsync(
        Guid userId,
        Guid requestId,
        AdjustDonationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.AdjustedQuantity <= 0)
            throw new ValidationException("Adjusted quantity must be greater than zero.");

        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        DonationRequest? donationRequest = null;
        string recipientName = string.Empty;
        Guid recipientUserId = Guid.Empty;
        string foodName = string.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            var donation = await _donationRepository.GetByIdAsync(donationRequest.DonationId, ct)
                ?? throw new NotFoundException("Donation", donationRequest.DonationId);

            if (donation.DonorId != donor.DonorId)
                throw new ForbiddenException("You do not own the donation for this request.");

            var utcNow = _dateTimeProvider.UtcNow;
            if (utcNow >= donation.EffectiveExpiry)
                throw new ConflictException("Cannot adjust a request for an expired donation.");

            var activeReserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, ct);
            var currentRequestReserved = donationRequest.IsActiveReservation ? (donationRequest.ApprovedQuantity ?? 0m) : 0m;
            var availablePool = donation.Quantity - (activeReserved - currentRequestReserved);

            if (request.AdjustedQuantity > availablePool)
                throw new ConflictException($"Adjusted quantity ({request.AdjustedQuantity}) exceeds available pool ({availablePool}).");

            var before = new { donationRequest.Status, donationRequest.ApprovedQuantity };
            donationRequest.AdjustApprovedQuantity(request.AdjustedQuantity);

            var newTotalReserved = (activeReserved - currentRequestReserved) + request.AdjustedQuantity;
            donation.RecalculateAllocationStatus(newTotalReserved);

            if (await _pickupRepository.GetByRequestIdAsync(donationRequest.RequestId, ct) is null)
                await _pickupRepository.AddAsync(new Pickup(Guid.NewGuid(), donationRequest.RequestId), ct);

            await _auditService.LogAsync(
                userId,
                "DonationRequest",
                donationRequest.RequestId,
                "QuantityAdjusted",
                before,
                new { donationRequest.Status, donationRequest.ApprovedQuantity },
                ct);

            await _unitOfWork.SaveChangesAsync(ct);

            recipientUserId = donationRequest.RecipientOrganization.UserId;
            recipientName = donationRequest.RecipientOrganization.OrganizationName;
            foodName = donation.FoodName;
        }, cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            recipientUserId,
            NotificationType.RequestPartiallyAccepted,
            $"Your allocation for '{foodName}' was adjusted to {request.AdjustedQuantity} units."),
            cancellationToken);

        return MapToDto(donationRequest!, recipientName);
    }

    public async Task<DonationRequestDto> ConfirmAdjustmentAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var recipient = await GetVerifiedActiveRecipientAsync(userId, cancellationToken);
        var donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new NotFoundException("DonationRequest", requestId);

        if (donationRequest.RecipientId != recipient.RecipientId)
            throw new ForbiddenException("You do not own this donation request.");

        var before = new { donationRequest.RequiresRecipientConfirmation, donationRequest.Status };
        try
        {
            donationRequest.ConfirmAdjustment();
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(
            userId,
            "DonationRequest",
            donationRequest.RequestId,
            "AdjustmentConfirmed",
            before,
            new { donationRequest.RequiresRecipientConfirmation, donationRequest.Status },
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            donationRequest.Donation.Donor.UserId,
            NotificationType.RequestAccepted,
            $"{recipient.OrganizationName} confirmed the adjusted quantity ({donationRequest.ApprovedQuantity} units) for '{donationRequest.Donation.FoodName}'."),
            cancellationToken);

        return MapToDto(donationRequest, recipient.OrganizationName);
    }

    public async Task<DonationRequestDto> DeclineAsync(
        Guid userId,
        Guid requestId,
        DeclineDonationRequestDto? request,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        var donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new NotFoundException("DonationRequest", requestId);

        if (donationRequest.Donation.DonorId != donor.DonorId)
            throw new ForbiddenException("You do not own the donation for this request.");

        try
        {
            donationRequest.Decline(request?.Reason);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            donationRequest.RecipientOrganization.UserId,
            NotificationType.RequestDeclined,
            $"Your request for '{donationRequest.Donation.FoodName}' was declined."),
            cancellationToken);

        return MapToDto(donationRequest, donationRequest.RecipientOrganization.OrganizationName);
    }

    public async Task<DonationRequestDto> CancelAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        DonationRequest? donationRequest = null;
        Guid donorUserId = Guid.Empty;
        string foodName = string.Empty;
        decimal releasedQuantity = 0m;
        Guid donationId = Guid.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            if (donationRequest.RecipientId != recipient.RecipientId)
                throw new ForbiddenException("You do not own this donation request.");

            var donation = await _donationRepository.GetByIdWithDetailsAsync(donationRequest.DonationId, ct)
                ?? throw new NotFoundException("Donation", donationRequest.DonationId);

            var wasReserved = donationRequest.IsActiveReservation;
            var releasedAmount = donationRequest.ApprovedQuantity ?? 0m;

            try
            {
                donationRequest.Cancel();
            }
            catch (InvalidOperationException ex)
            {
                throw new ConflictException(ex.Message, ex);
            }

            if (wasReserved)
            {
                var pickup = await _pickupRepository.GetByRequestIdAsync(donationRequest.RequestId, ct);
                pickup?.MarkCancelled();

                var utcNow = _dateTimeProvider.UtcNow;
                if (utcNow >= donation.EffectiveExpiry)
                {
                    donation.MarkExpired();
                }
                else
                {
                    var activeReserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, ct);
                    var remainingReserved = Math.Max(0m, activeReserved - releasedAmount);
                    donation.RecalculateAllocationStatus(remainingReserved);
                    releasedQuantity = releasedAmount;
                    donationId = donation.DonationId;
                }
            }

            await _unitOfWork.SaveChangesAsync(ct);

            donorUserId = donation.Donor.UserId;
            foodName = donation.FoodName;
        }, cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            donorUserId,
            NotificationType.RequestCancelled,
            $"{recipient.OrganizationName} cancelled their request for '{foodName}'."),
            cancellationToken);

        if (releasedQuantity > 0 && _waitlistService is not null)
            await _waitlistService.NotifyNextEligibleAsync(donationId, releasedQuantity, cancellationToken);

        if (releasedQuantity > 0 && _reliabilityScoreService is not null)
            await _reliabilityScoreService.RecalculateAsync(recipient.RecipientId, cancellationToken);

        return MapToDto(donationRequest!, recipient.OrganizationName);
    }

    private async Task<RecipientOrganization> GetVerifiedActiveRecipientAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.Role != UserRole.RecipientOrganization)
            throw new ForbiddenException("Only RecipientOrganization accounts can submit donation requests.");
        if (user.AccountStatus != AccountStatus.Active)
            throw new ForbiddenException("Your account must be Active to request donations.");

        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        if (recipient.VerificationStatus != VerificationStatus.Approved)
            throw new ForbiddenException("Your organization must be verified by an administrator.");

        return recipient;
    }

    private static DonationRequestDto MapToDto(DonationRequest request, string recipientName)
    {
        var revealContact = request.IsActiveReservation || request.Status == DonationRequestStatus.Completed;
        PartyContactDto? donorContact = null;
        PartyContactDto? recipientContact = null;

        if (revealContact)
        {
            if (request.Donation?.Donor?.User is not null)
            {
                donorContact = new PartyContactDto(
                    request.Donation.Donor.BusinessName,
                    request.Donation.Donor.User.Email,
                    request.Donation.Location?.Address);
            }

            if (request.RecipientOrganization?.User is not null)
            {
                recipientContact = new PartyContactDto(
                    request.RecipientOrganization.OrganizationName,
                    request.RecipientOrganization.User.Email);
            }
        }

        return new DonationRequestDto(
            request.RequestId,
            request.DonationId,
            request.RecipientId,
            recipientName,
            request.RequestedQuantity,
            request.ApprovedQuantity,
            request.ActualQuantity,
            request.Status,
            request.ExpectedArrivalAt,
            request.CreatedAt,
            request.DecisionReason,
            request.RequiresRecipientConfirmation,
            donorContact,
            recipientContact);
    }
}
