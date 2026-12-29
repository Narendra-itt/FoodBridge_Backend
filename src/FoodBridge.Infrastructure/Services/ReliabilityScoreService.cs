using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.Reliability;
using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Infrastructure.Services;

public sealed class ReliabilityScoreService : IReliabilityScoreService
{
    private const int RollingWindowDays = 90;
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public ReliabilityScoreService(
        ApplicationDbContext dbContext,
        IAuditService auditService,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _dbContext = dbContext;
        _auditService = auditService;
        _notificationService = notificationService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<decimal> RecalculateAsync(Guid recipientId, CancellationToken cancellationToken = default)
    {
        var recipient = await _dbContext.RecipientOrganizations
            .FirstOrDefaultAsync(r => r.RecipientId == recipientId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", recipientId);

        var (formulaScore, _, _, _, _) = await ComputeMetricsAsync(recipientId, cancellationToken);
        var effectiveScore = Math.Clamp(formulaScore + recipient.ScoreOffset, 0m, 100m);
        recipient.UpdateReliabilityScore(effectiveScore);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return effectiveScore;
    }

    public async Task<ReliabilityBreakdownDto> GetMyReliabilityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var recipient = await _dbContext.RecipientOrganizations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        return await BuildBreakdownAsync(recipient, cancellationToken);
    }

    public async Task<ReliabilityBreakdownDto> GetRecipientReliabilityAsync(Guid recipientId, CancellationToken cancellationToken = default)
    {
        var recipient = await _dbContext.RecipientOrganizations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RecipientId == recipientId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", recipientId);

        return await BuildBreakdownAsync(recipient, cancellationToken);
    }

    public async Task<ReliabilityAppealDto> SubmitAppealAsync(
        Guid userId,
        SubmitReliabilityAppealRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ValidationException("Appeal reason is required.");

        var recipient = await _dbContext.RecipientOrganizations
            .FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var utcNow = _dateTimeProvider.UtcNow;
        var appeal = new ReliabilityAppeal(
            Guid.NewGuid(),
            recipient.RecipientId,
            request.Reason,
            utcNow,
            request.RequestId);

        await _dbContext.ReliabilityAppeals.AddAsync(appeal, cancellationToken);
        await _auditService.LogAsync(
            userId,
            "ReliabilityAppeal",
            appeal.AppealId,
            "ReliabilityAppealSubmitted",
            null,
            new { recipient.RecipientId, appeal.RequestId, appeal.Reason },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAppeal(appeal, recipient.OrganizationName);
    }

    public async Task<PagedResult<ReliabilityAppealDto>> GetAppealsAsync(
        ReliabilityAppealStatus? status,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ReliabilityAppeals
            .AsNoTracking()
            .Include(a => a.RecipientOrganization)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var skip = (paging.NormalizedPageNumber - 1) * paging.NormalizedPageSize;
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip(skip)
            .Take(paging.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReliabilityAppealDto>(
            items.Select(a => MapAppeal(a, a.RecipientOrganization.OrganizationName)).ToList(),
            total,
            paging.NormalizedPageNumber,
            paging.NormalizedPageSize);
    }

    public async Task<ReliabilityBreakdownDto> OverrideScoreAsync(
        Guid adminUserId,
        Guid recipientId,
        AdminReliabilityOverrideRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NewScore < 0m || request.NewScore > 100m)
            throw new ValidationException("Reliability score must be between 0 and 100.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ValidationException("Correction reason is required.");

        var recipient = await _dbContext.RecipientOrganizations
            .FirstOrDefaultAsync(r => r.RecipientId == recipientId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", recipientId);

        var before = new { recipient.ReliabilityScore, recipient.ScoreOffset };
        var (formulaScore, _, _, _, _) = await ComputeMetricsAsync(recipientId, cancellationToken);
        recipient.SetScoreOffset(request.NewScore - formulaScore);
        recipient.UpdateReliabilityScore(request.NewScore);

        await _auditService.LogAsync(
            adminUserId,
            "RecipientOrganization",
            recipient.RecipientId,
            "ReliabilityScoreOverridden",
            before,
            new { recipient.ReliabilityScore, recipient.ScoreOffset, Reason = request.Reason.Trim() },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(new NotificationMessage(
            recipient.UserId,
            NotificationType.AccountStatusChanged,
            $"Your organization's reliability score was updated to {recipient.ReliabilityScore:0.##} by an administrator. Reason: {request.Reason.Trim()}"),
            cancellationToken);

        return await BuildBreakdownAsync(recipient, cancellationToken);
    }

    public async Task<ReliabilityAppealDto> ResolveAppealAsync(
        Guid adminUserId,
        Guid appealId,
        ResolveReliabilityAppealRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.AdminNotes))
            throw new ValidationException("Admin notes are required.");
        if (request.AdjustedScore.HasValue && (request.AdjustedScore.Value < 0m || request.AdjustedScore.Value > 100m))
            throw new ValidationException("Adjusted score must be between 0 and 100.");

        var appeal = await _dbContext.ReliabilityAppeals
            .Include(a => a.RecipientOrganization)
            .FirstOrDefaultAsync(a => a.AppealId == appealId, cancellationToken)
            ?? throw new NotFoundException("ReliabilityAppeal", appealId);

        var utcNow = _dateTimeProvider.UtcNow;
        var before = new
        {
            appeal.Status,
            appeal.AdjustedScore,
            RecipientScore = appeal.RecipientOrganization.ReliabilityScore
        };

        try
        {
            appeal.Resolve(request.Approve, adminUserId, request.AdminNotes, utcNow, request.AdjustedScore);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        if (request.Approve && request.AdjustedScore.HasValue)
        {
            var (formulaScore, _, _, _, _) = await ComputeMetricsAsync(appeal.RecipientId, cancellationToken);
            appeal.RecipientOrganization.SetScoreOffset(request.AdjustedScore.Value - formulaScore);
            appeal.RecipientOrganization.UpdateReliabilityScore(request.AdjustedScore.Value);
        }
        else if (request.Approve)
        {
            var (formulaScore, _, _, _, _) = await ComputeMetricsAsync(appeal.RecipientId, cancellationToken);
            appeal.RecipientOrganization.SetScoreOffset(appeal.RecipientOrganization.ScoreOffset + 10m);
            var effective = Math.Clamp(formulaScore + appeal.RecipientOrganization.ScoreOffset, 0m, 100m);
            appeal.RecipientOrganization.UpdateReliabilityScore(effective);
        }

        await _auditService.LogAsync(
            adminUserId,
            "ReliabilityAppeal",
            appeal.AppealId,
            request.Approve ? "ReliabilityAppealApproved" : "ReliabilityAppealRejected",
            before,
            new
            {
                appeal.Status,
                appeal.AdjustedScore,
                RecipientScore = appeal.RecipientOrganization.ReliabilityScore,
                appeal.AdminNotes
            },
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var statusWord = request.Approve ? "approved" : "rejected";
        await _notificationService.SendAsync(new NotificationMessage(
            appeal.RecipientOrganization.UserId,
            NotificationType.AccountStatusChanged,
            $"Your reliability score appeal was {statusWord}. Notes: {appeal.AdminNotes}"),
            cancellationToken);

        return MapAppeal(appeal, appeal.RecipientOrganization.OrganizationName);
    }

    private async Task<ReliabilityBreakdownDto> BuildBreakdownAsync(
        RecipientOrganization recipient,
        CancellationToken cancellationToken)
    {
        var (formulaScore, completedPickups, recipientCancellations, confirmedNoShows, unresolvedIncidents) =
            await ComputeMetricsAsync(recipient.RecipientId, cancellationToken);
        var computedScore = Math.Clamp(formulaScore + recipient.ScoreOffset, 0m, 100m);

        var appeals = await _dbContext.ReliabilityAppeals
            .AsNoTracking()
            .Where(a => a.RecipientId == recipient.RecipientId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var offsetNote = recipient.ScoreOffset != 0m
            ? $" Admin adjustment offset: {(recipient.ScoreOffset > 0 ? "+" : "")}{recipient.ScoreOffset:0.##}."
            : string.Empty;

        var explanation =
            $"Rolling {RollingWindowDays}-day score starts at 80: +{Math.Min(20, completedPickups * 4)} from {completedPickups} completed pickup(s), " +
            $"-{recipientCancellations * 5} from {recipientCancellations} recipient cancellation(s) of accepted requests, " +
            $"-{confirmedNoShows * 10} from {confirmedNoShows} confirmed no-show(s), " +
            $"-{unresolvedIncidents * 8} from {unresolvedIncidents} unresolved incident(s). " +
            $"Donor cancellations and expired/unsafe food events are excluded.{offsetNote}";

        return new ReliabilityBreakdownDto(
            recipient.RecipientId,
            recipient.OrganizationName,
            recipient.ReliabilityScore,
            computedScore,
            RollingWindowDays,
            completedPickups,
            recipientCancellations,
            confirmedNoShows,
            unresolvedIncidents,
            explanation,
            appeals.Select(a => MapAppeal(a, recipient.OrganizationName)).ToList());
    }

    private async Task<(decimal ComputedScore, int CompletedPickups, int RecipientCancellations, int ConfirmedNoShows, int UnresolvedIncidents)>
        ComputeMetricsAsync(Guid recipientId, CancellationToken cancellationToken)
    {
        var since = _dateTimeProvider.UtcNow.AddDays(-RollingWindowDays);

        var requests = await _dbContext.DonationRequests
            .AsNoTracking()
            .Include(r => r.Donation)
            .Where(r => r.RecipientId == recipientId && r.CreatedAt >= since)
            .ToListAsync(cancellationToken);

        var completedPickups = requests.Count(r => r.Status == DonationRequestStatus.Completed);
        var confirmedNoShows = requests.Count(r => r.Status == DonationRequestStatus.NoShow);

        // Exclude cancellations caused by donor cancellation or expired/unsafe food.
        var recipientCancellations = requests.Count(r =>
            r.Status == DonationRequestStatus.Cancelled
            && r.ApprovedQuantity.HasValue
            && r.Donation.Status != DonationStatus.Cancelled
            && r.Donation.Status != DonationStatus.Expired);

        var recipientUserId = await _dbContext.RecipientOrganizations
            .AsNoTracking()
            .Where(r => r.RecipientId == recipientId)
            .Select(r => r.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        var requestIds = requests.Select(r => r.RequestId).ToList();
        var unresolvedIncidents = await _dbContext.Complaints
            .AsNoTracking()
            .CountAsync(c =>
                requestIds.Contains(c.RequestId)
                && c.RaisedByUserId != recipientUserId
                && (c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderReview)
                && c.CreatedAt >= since,
                cancellationToken);

        var rawScore = 80m
            + Math.Min(20m, completedPickups * 4m)
            - (recipientCancellations * 5m)
            - (confirmedNoShows * 10m)
            - (unresolvedIncidents * 8m);

        var clamped = Math.Clamp(rawScore, 0m, 100m);
        return (Math.Round(clamped, 2, MidpointRounding.AwayFromZero), completedPickups, recipientCancellations, confirmedNoShows, unresolvedIncidents);
    }

    private static ReliabilityAppealDto MapAppeal(ReliabilityAppeal appeal, string organizationName) =>
        new(
            appeal.AppealId,
            appeal.RecipientId,
            organizationName,
            appeal.RequestId,
            appeal.Reason,
            appeal.Status,
            appeal.AdminNotes,
            appeal.AdjustedScore,
            appeal.CreatedAt,
            appeal.ReviewedAt);
}
