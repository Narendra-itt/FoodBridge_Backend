using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.DonationRequests;
using FoodBridge.Application.Features.Reliability;
using FoodBridge.Application.Features.Waitlists;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Pickups;

public sealed class PickupService : IPickupService
{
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

    public PickupService(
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
        IReliabilityScoreService? reliabilityScoreService = null)
    {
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
    }

    public async Task<PickupOutcomeDto> ConfirmDonorHandoverAsync(
        Guid userId,
        Guid requestId,
        ConfirmHandoverRequest request,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        return await ConfirmHandoverInternalAsync(
            userId,
            requestId,
            isDonor: true,
            ownerProfileId: donor.DonorId,
            request,
            cancellationToken);
    }

    public async Task<PickupOutcomeDto> ConfirmRecipientHandoverAsync(
        Guid userId,
        Guid requestId,
        ConfirmHandoverRequest request,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        return await ConfirmHandoverInternalAsync(
            userId,
            requestId,
            isDonor: false,
            ownerProfileId: recipient.RecipientId,
            request,
            cancellationToken);
    }

    public async Task<PickupOutcomeDto> ReportNoShowAsync(
        Guid userId,
        Guid requestId,
        ReportNoShowRequest? request,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        DonationRequest? donationRequest = null;
        Pickup? pickup = null;
        Guid recipientUserId = Guid.Empty;
        string foodName = string.Empty;
        decimal releasedAmount = 0m;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            var donation = await _donationRepository.GetByIdAsync(donationRequest.DonationId, ct)
                ?? throw new NotFoundException("Donation", donationRequest.DonationId);

            if (donation.DonorId != donor.DonorId)
                throw new ForbiddenException("You do not own the donation for this request.");

            var utcNow = _dateTimeProvider.UtcNow;
            releasedAmount = donationRequest.ApprovedQuantity ?? 0m;
            var before = new { donationRequest.Status };

            try
            {
                donationRequest.MarkNoShow();
            }
            catch (InvalidOperationException ex)
            {
                throw new ConflictException(ex.Message, ex);
            }

            pickup = await EnsurePickupAsync(donationRequest.RequestId, ct);
            pickup.MarkNoShow(utcNow, request?.Notes);

            if (utcNow >= donation.EffectiveExpiry)
            {
                donation.MarkExpired();
            }
            else
            {
                var activeReserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, ct);
                var remainingReserved = Math.Max(0m, activeReserved - releasedAmount);
                donation.RecalculateAllocationStatus(remainingReserved);
            }

            await _auditService.LogAsync(userId, "DonationRequest", donationRequest.RequestId, "NoShowRecorded", before, new { donationRequest.Status, DonationStatus = donation.Status }, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            recipientUserId = donationRequest.RecipientOrganization.UserId;
            foodName = donation.FoodName;
        }, cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            recipientUserId,
            NotificationType.NoShowRecorded,
            $"A no-show was recorded for your pickup of '{foodName}'."),
            cancellationToken);

        if (releasedAmount > 0 && _reliabilityScoreService is not null)
            await _reliabilityScoreService.RecalculateAsync(donationRequest!.RecipientId, cancellationToken);

        return MapOutcome(donationRequest!, pickup!);
    }

    public async Task<PickupOutcomeDto> ReportDiscrepancyAsync(
        Guid userId,
        Guid requestId,
        ReportDiscrepancyRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ValidationException("Discrepancy reason is required.");

        DonationRequest? donationRequest = null;
        Pickup? pickup = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            var isDonor = donationRequest.Donation.Donor.UserId == userId;
            var isRecipient = donationRequest.RecipientOrganization.UserId == userId;
            if (!isDonor && !isRecipient)
                throw new ForbiddenException("You are not a party to this donation request.");

            var utcNow = _dateTimeProvider.UtcNow;
            var before = new { donationRequest.Status };

            donationRequest.RecordDiscrepancy(
                isDonor ? request.ReportedQuantity : null,
                isRecipient ? request.ReportedQuantity : null,
                request.Reason);

            pickup = await EnsurePickupAsync(donationRequest.RequestId, ct);
            pickup.MarkDisputed(utcNow, request.Reason);

            await _auditService.LogAsync(userId, "DonationRequest", donationRequest.RequestId, "DiscrepancyReported", before, new { donationRequest.Status, request.ReportedQuantity, request.Reason }, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return MapOutcome(donationRequest!, pickup!);
    }

    private async Task<PickupOutcomeDto> ConfirmHandoverInternalAsync(
        Guid userId,
        Guid requestId,
        bool isDonor,
        Guid ownerProfileId,
        ConfirmHandoverRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ActualQuantity < 0)
            throw new ValidationException("Actual quantity cannot be negative.");

        DonationRequest? donationRequest = null;
        Pickup? pickup = null;
        Guid donorUserId = Guid.Empty;
        Guid recipientUserId = Guid.Empty;
        string foodName = string.Empty;
        decimal releasedUncollected = 0m;
        Guid donationIdForWaitlist = Guid.Empty;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, ct)
                ?? throw new NotFoundException("DonationRequest", requestId);

            var donation = await _donationRepository.GetByIdWithDetailsAsync(donationRequest.DonationId, ct)
                ?? throw new NotFoundException("Donation", donationRequest.DonationId);

            if (isDonor && donation.DonorId != ownerProfileId)
                throw new ForbiddenException("You do not own the donation for this request.");
            if (!isDonor && donationRequest.RecipientId != ownerProfileId)
                throw new ForbiddenException("You do not own this donation request.");
            if (donationRequest.RequiresRecipientConfirmation)
                throw new ConflictException("The recipient organization must confirm the adjusted quantity before handover can be confirmed.");

            var utcNow = _dateTimeProvider.UtcNow;
            if (utcNow >= donation.SafeUntil)
                throw new ConflictException("Cannot confirm handover after the food-safety deadline has passed.");

            var before = new { donationRequest.Status, donationRequest.ActualQuantity };

            try
            {
                if (isDonor)
                    donationRequest.RecordDonorConfirmation(request.ActualQuantity, utcNow);
                else
                    donationRequest.RecordRecipientConfirmation(request.ActualQuantity, utcNow);
            }
            catch (InvalidOperationException ex)
            {
                throw new ConflictException(ex.Message, ex);
            }

            pickup = await EnsurePickupAsync(donationRequest.RequestId, ct);
            if (donationRequest.Status == DonationRequestStatus.Completed)
            {
                pickup.MarkHandedOver(utcNow, request.EvidenceReference);
                await _unitOfWork.SaveChangesAsync(ct);

                var totalAllocated = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, ct);
                var uncollected = Math.Max(0m, (donationRequest.ApprovedQuantity ?? 0m) - (donationRequest.ActualQuantity ?? 0m));

                var allRequests = await _requestRepository.GetByDonationIdAsync(donation.DonationId, 0, int.MaxValue, ct);
                var hasActiveReservations = allRequests.Any(r => r.IsActiveReservation);
                var completedQuantity = allRequests
                    .Where(r => r.Status == DonationRequestStatus.Completed)
                    .Sum(r => r.ActualQuantity ?? r.ApprovedQuantity ?? 0m);

                if (!hasActiveReservations && completedQuantity >= donation.Quantity)
                {
                    donation.MarkCompleted();
                }
                else if (uncollected > 0m && utcNow < donation.EffectiveExpiry)
                {
                    donation.RecalculateAllocationStatus(totalAllocated);
                    releasedUncollected = uncollected;
                    donationIdForWaitlist = donation.DonationId;
                }

                await _auditService.LogAsync(userId, "DonationRequest", donationRequest.RequestId, "RequestCompleted", before, new { donationRequest.Status, donationRequest.ActualQuantity, ReleasedUncollected = releasedUncollected }, ct);
            }
            else if (donationRequest.Status == DonationRequestStatus.Disputed)
            {
                pickup.MarkDisputed(utcNow, $"Quantity mismatch: Donor={donationRequest.DonorReportedQuantity}, Recipient={donationRequest.RecipientReportedQuantity}");
                await _auditService.LogAsync(userId, "DonationRequest", donationRequest.RequestId, "HandoverDisputed", before, new { donationRequest.Status, donationRequest.DonorReportedQuantity, donationRequest.RecipientReportedQuantity }, ct);
            }
            else
            {
                await _auditService.LogAsync(userId, "DonationRequest", donationRequest.RequestId, "PickupConfirmed", before, new { donationRequest.Status, request.ActualQuantity }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);

            donorUserId = donation.Donor?.UserId ?? Guid.Empty;
            recipientUserId = donationRequest.RecipientOrganization?.UserId ?? Guid.Empty;
            foodName = donation.FoodName;
        }, cancellationToken);

        if (donationRequest!.Status == DonationRequestStatus.Completed)
        {
            if (donorUserId != Guid.Empty)
                await _notificationService.SendAsync(new NotificationMessage(donorUserId, NotificationType.HandoverConfirmed, $"Handover completed for '{foodName}' ({donationRequest.ActualQuantity} units)."), cancellationToken);
            if (recipientUserId != Guid.Empty)
                await _notificationService.SendAsync(new NotificationMessage(recipientUserId, NotificationType.HandoverConfirmed, $"Handover completed for '{foodName}' ({donationRequest.ActualQuantity} units)."), cancellationToken);

            if (_reliabilityScoreService is not null)
                await _reliabilityScoreService.RecalculateAsync(donationRequest.RecipientId, cancellationToken);

            if (releasedUncollected > 0m && _waitlistService is not null)
                await _waitlistService.NotifyNextEligibleAsync(donationIdForWaitlist, releasedUncollected, cancellationToken);
        }

        return MapOutcome(donationRequest, pickup!);
    }

    private async Task<Pickup> EnsurePickupAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var existing = await _pickupRepository.GetByRequestIdAsync(requestId, cancellationToken);
        if (existing is not null)
            return existing;

        var created = new Pickup(Guid.NewGuid(), requestId);
        await _pickupRepository.AddAsync(created, cancellationToken);
        return created;
    }

    private static PickupOutcomeDto MapOutcome(DonationRequest request, Pickup pickup)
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

        return new PickupOutcomeDto(
            request.RequestId,
            request.Status,
            pickup.PickupStatus,
            request.ActualQuantity,
            request.DonorReportedQuantity,
            request.RecipientReportedQuantity,
            pickup.HandoverAt,
            pickup.NoShowAt,
            pickup.DiscrepancyNotes,
            donorContact,
            recipientContact);
    }
}
