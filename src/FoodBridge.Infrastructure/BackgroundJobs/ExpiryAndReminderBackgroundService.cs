using FoodBridge.Application.Features.Waitlists;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Enums;
using FoodBridge.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FoodBridge.Infrastructure.BackgroundJobs;

/// <summary>
/// Idempotent background worker that expires overdue donations/pending requests and sends pickup reminders.
/// </summary>
public sealed class ExpiryAndReminderBackgroundService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ReminderWindow = TimeSpan.FromMinutes(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiryAndReminderBackgroundService> _logger;

    public ExpiryAndReminderBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpiryAndReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunCycleAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in ExpiryAndReminderBackgroundService.");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    public async Task RunCycleAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
        var donationRepo = scope.ServiceProvider.GetRequiredService<IDonationRepository>();
        var requestRepo = scope.ServiceProvider.GetRequiredService<IDonationRequestRepository>();
        var waitlistRepo = scope.ServiceProvider.GetRequiredService<IWaitlistRepository>();
        var notificationRepo = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var waitlistService = scope.ServiceProvider.GetService<IWaitlistService>();

        var utcNow = dateTimeProvider.UtcNow;

        await ExpirePendingRequestsAsync(utcNow, requestRepo, notificationService, unitOfWork, cancellationToken);
        await ExpireDonationsAsync(utcNow, donationRepo, requestRepo, waitlistRepo, notificationService, auditService, unitOfWork, cancellationToken);
        await ExpireWaitlistOffersAsync(utcNow, dbContext, requestRepo, waitlistService, unitOfWork, cancellationToken);
        await SendPickupRemindersAsync(utcNow, requestRepo, notificationRepo, notificationService, cancellationToken);
    }

    private static async Task ExpireWaitlistOffersAsync(
        DateTimeOffset utcNow,
        ApplicationDbContext dbContext,
        IDonationRequestRepository requestRepo,
        IWaitlistService? waitlistService,
        IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        var expiredOffers = await dbContext.WaitlistEntries
            .Include(w => w.Donation)
            .Where(w => w.Status == WaitlistStatus.Offered
                     && w.OfferExpiresAt.HasValue
                     && w.OfferExpiresAt.Value <= utcNow)
            .ToListAsync(cancellationToken);

        if (expiredOffers.Count == 0)
            return;

        foreach (var offer in expiredOffers)
            offer.MarkExpired();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (waitlistService is null)
            return;

        var eligibleDonations = expiredOffers
            .Select(o => o.Donation)
            .DistinctBy(d => d.DonationId)
            .Where(d => d.Status is DonationStatus.Available or DonationStatus.PartiallyReserved
                     && utcNow < d.EffectiveExpiry);

        foreach (var donation in eligibleDonations)
        {
            var reserved = await requestRepo.GetActiveReservedQuantityAsync(donation.DonationId, cancellationToken);
            var remaining = donation.Quantity - reserved;
            if (remaining > 0m)
                await waitlistService.NotifyNextEligibleAsync(donation.DonationId, remaining, cancellationToken);
        }
    }

    private static async Task ExpirePendingRequestsAsync(
        DateTimeOffset utcNow,
        IDonationRequestRepository requestRepo,
        INotificationService notificationService,
        IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        var pendingExpired = await requestRepo.GetPendingExpiredAsync(utcNow, cancellationToken);
        if (pendingExpired.Count == 0)
            return;

        foreach (var req in pendingExpired)
            req.MarkExpired();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var req in pendingExpired)
        {
            await notificationService.SendAsync(new NotificationMessage(
                req.RecipientOrganization.UserId,
                NotificationType.DonationExpiring,
                $"Your pending request for '{req.Donation.FoodName}' has expired."),
                cancellationToken);
        }
    }

    private static async Task ExpireDonationsAsync(
        DateTimeOffset utcNow,
        IDonationRepository donationRepo,
        IDonationRequestRepository requestRepo,
        IWaitlistRepository waitlistRepo,
        INotificationService notificationService,
        IAuditService auditService,
        IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        var expirable = await donationRepo.GetExpirableAsync(utcNow, cancellationToken);
        var expiredWaitlistEntries = await waitlistRepo.GetActiveForExpiredDonationsAsync(utcNow, cancellationToken);
        if (expirable.Count == 0 && expiredWaitlistEntries.Count == 0)
            return;

        foreach (var waitlistEntry in expiredWaitlistEntries)
            waitlistEntry.MarkExpired();

        var donorNotifications = new List<(Guid UserId, string FoodName)>();

        foreach (var donation in expirable)
        {
            var before = new { donation.Status };
            donation.MarkExpired();

            var activeRequests = await requestRepo.GetActiveByDonationIdAsync(donation.DonationId, cancellationToken);
            foreach (var req in activeRequests)
                req.MarkExpired();

            await auditService.LogAsync(null, "Donation", donation.DonationId, "AutoExpired", before, new { donation.Status }, cancellationToken);
            donorNotifications.Add((donation.Donor.UserId, donation.FoodName));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var (userId, foodName) in donorNotifications)
        {
            await notificationService.SendAsync(new NotificationMessage(
                userId,
                NotificationType.DonationExpiring,
                $"Donation '{foodName}' has reached its expiry deadline and is now Expired."),
                cancellationToken);
        }
    }

    private static async Task SendPickupRemindersAsync(
        DateTimeOffset utcNow,
        IDonationRequestRepository requestRepo,
        INotificationRepository notificationRepo,
        INotificationService notificationService,
        CancellationToken cancellationToken)
    {
        var upcoming = await requestRepo.GetUpcomingPickupsAsync(utcNow, utcNow.Add(ReminderWindow), cancellationToken);
        foreach (var req in upcoming)
        {
            var marker = req.RequestId.ToString();
            var recipientUserId = req.RecipientOrganization.UserId;
            if (await notificationRepo.ExistsReminderForRequestAsync(recipientUserId, marker, cancellationToken))
                continue;

            await notificationService.SendAsync(new NotificationMessage(
                recipientUserId,
                NotificationType.PickupReminder,
                $"Reminder [{marker}]: Pickup for '{req.Donation.FoodName}' is due by {req.Donation.PickupDeadline:O}."),
                cancellationToken);
        }
    }
}
