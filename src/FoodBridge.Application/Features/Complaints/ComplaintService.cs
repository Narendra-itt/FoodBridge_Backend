using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Complaints;

public sealed class ComplaintService : IComplaintService
{
    private readonly IComplaintRepository _complaintRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly INotificationService? _notificationService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public ComplaintService(
        IComplaintRepository complaintRepository,
        IDonationRequestRepository requestRepository,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        INotificationService? notificationService = null)
    {
        _complaintRepository = complaintRepository;
        _requestRepository = requestRepository;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<ComplaintDto> SubmitAsync(
        Guid userId,
        CreateComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Category))
            throw new ValidationException("Complaint category is required.");
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ValidationException("Complaint description is required.");

        var donationRequest = await _requestRepository.GetByIdWithDetailsAsync(request.RequestId, cancellationToken)
            ?? throw new NotFoundException("DonationRequest", request.RequestId);

        var isParticipant = donationRequest.Donation.Donor.UserId == userId
            || donationRequest.RecipientOrganization.UserId == userId;

        if (!isParticipant)
            throw new ForbiddenException("Only participants of this donation request may submit a complaint.");

        var complaint = new Complaint(
            Guid.NewGuid(),
            donationRequest.RequestId,
            userId,
            request.Category,
            request.Description,
            _dateTimeProvider.UtcNow);

        await _complaintRepository.AddAsync(complaint, cancellationToken);
        await _auditService.LogAsync(
            userId,
            "Complaint",
            complaint.ComplaintId,
            "Submitted",
            null,
            new { complaint.RequestId, complaint.Category, complaint.Status },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_notificationService is not null)
        {
            await _notificationService.SendAsync(new NotificationMessage(
                userId,
                NotificationType.ComplaintSubmitted,
                $"Your complaint ({complaint.Category}) has been received and is queued for administrator review."),
                cancellationToken);
        }

        var created = await _complaintRepository.GetByIdWithDetailsAsync(complaint.ComplaintId, cancellationToken) ?? complaint;
        return MapToDto(created);
    }

    public async Task<PagedResult<ComplaintDto>> GetMineAsync(
        Guid userId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await _complaintRepository.GetByUserIdAsync(userId, skip, paging.NormalizedPageSize, cancellationToken);
        var total = await _complaintRepository.CountByUserIdAsync(userId, cancellationToken);
        return new PagedResult<ComplaintDto>(items.Select(MapToDto).ToList(), total, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    public async Task<PagedResult<ComplaintDto>> GetAllForAdminAsync(
        ComplaintStatus? status,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await _complaintRepository.GetAllAsync(status, skip, paging.NormalizedPageSize, cancellationToken);
        var total = await _complaintRepository.CountAllAsync(status, cancellationToken);
        return new PagedResult<ComplaintDto>(items.Select(MapToDto).ToList(), total, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    public async Task<ComplaintDto> ResolveAsync(
        Guid adminUserId,
        Guid complaintId,
        ResolveComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Resolution))
            throw new ValidationException("Resolution notes are required.");

        var complaint = await _complaintRepository.GetByIdWithDetailsAsync(complaintId, cancellationToken)
            ?? throw new NotFoundException("Complaint", complaintId);

        if (complaint.Status is ComplaintStatus.Resolved or ComplaintStatus.Dismissed)
            throw new ConflictException("This complaint has already been closed.");

        var before = new { complaint.Status, complaint.Resolution };
        complaint.Resolve(adminUserId, request.Resolution, _dateTimeProvider.UtcNow, request.Dismiss);

        await _auditService.LogAsync(
            adminUserId,
            "Complaint",
            complaint.ComplaintId,
            request.Dismiss ? "Dismissed" : "Resolved",
            before,
            new { complaint.Status, complaint.Resolution, complaint.ResolvedAt },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_notificationService is not null)
        {
            await _notificationService.SendAsync(new NotificationMessage(
                complaint.RaisedByUserId,
                NotificationType.ComplaintResolved,
                $"Your complaint ({complaint.Category}) was {complaint.Status}: {complaint.Resolution}"),
                cancellationToken);
        }

        return MapToDto(complaint);
    }

    private static ComplaintDto MapToDto(Complaint c) =>
        new(
            c.ComplaintId,
            c.RequestId,
            c.RaisedByUserId,
            c.RaisedByUser?.Name ?? string.Empty,
            c.Category,
            c.Description,
            c.Status,
            c.Resolution,
            c.CreatedAt,
            c.ResolvedAt);
}
