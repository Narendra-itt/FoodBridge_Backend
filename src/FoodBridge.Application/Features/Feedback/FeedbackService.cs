using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Feedback;

public sealed class FeedbackService : IFeedbackService
{
    private readonly IFeedbackRepository _feedbackRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public FeedbackService(
        IFeedbackRepository feedbackRepository,
        IDonationRequestRepository requestRepository,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _feedbackRepository = feedbackRepository;
        _requestRepository = requestRepository;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<FeedbackDto> SubmitAsync(
        Guid userId,
        Guid requestId,
        SubmitFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Rating is < 1 or > 5)
            throw new ValidationException("Rating must be between 1 and 5.");

        var donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new NotFoundException("DonationRequest", requestId);

        if (donationRequest.Status != DonationRequestStatus.Completed)
            throw new ConflictException("Feedback can only be submitted after the pickup request is Completed.");

        var donorUserId = donationRequest.Donation.Donor.UserId;
        var recipientUserId = donationRequest.RecipientOrganization.UserId;

        Guid revieweeUserId;
        if (userId == donorUserId)
            revieweeUserId = recipientUserId;
        else if (userId == recipientUserId)
            revieweeUserId = donorUserId;
        else
            throw new ForbiddenException("Only the donor or recipient on this request may submit feedback.");

        if (await _feedbackRepository.ExistsForRequestAndReviewerAsync(requestId, userId, cancellationToken))
            throw new ConflictException("You have already submitted feedback for this request.");

        var feedback = new Domain.Entities.Feedback(
            Guid.NewGuid(),
            requestId,
            userId,
            revieweeUserId,
            request.Rating,
            request.Comment,
            _dateTimeProvider.UtcNow);

        await _feedbackRepository.AddAsync(feedback, cancellationToken);
        await _auditService.LogAsync(
            userId,
            "Feedback",
            feedback.FeedbackId,
            "Submitted",
            null,
            new { feedback.RequestId, feedback.Rating },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new FeedbackDto(
            feedback.FeedbackId,
            feedback.RequestId,
            feedback.ReviewerUserId,
            string.Empty,
            feedback.RevieweeUserId,
            feedback.Rating,
            feedback.Comment,
            feedback.CreatedAt);
    }

    public async Task<IReadOnlyList<FeedbackDto>> GetForRequestAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var donationRequest = await _requestRepository.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new NotFoundException("DonationRequest", requestId);

        var isParticipant = donationRequest.Donation.Donor.UserId == userId
            || donationRequest.RecipientOrganization.UserId == userId;

        if (!isParticipant)
            throw new ForbiddenException("You do not have access to feedback for this request.");

        var list = await _feedbackRepository.GetByRequestIdAsync(requestId, cancellationToken);
        return list
            .Select(f => new FeedbackDto(
                f.FeedbackId,
                f.RequestId,
                f.ReviewerUserId,
                f.ReviewerUser?.Name ?? string.Empty,
                f.RevieweeUserId,
                f.Rating,
                f.Comment,
                f.CreatedAt))
            .ToList();
    }
}
