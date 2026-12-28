using System.Net;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Infrastructure.Notifications;

public sealed class InAppNotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealTimeNotificationDispatcher? _realTimeDispatcher;
    private readonly IUserRepository? _userRepository;
    private readonly IEmailService? _emailService;

    public InAppNotificationService(
        INotificationRepository notificationRepository,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IRealTimeNotificationDispatcher? realTimeDispatcher = null,
        IUserRepository? userRepository = null,
        IEmailService? emailService = null)
    {
        _notificationRepository = notificationRepository;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _realTimeDispatcher = realTimeDispatcher;
        _userRepository = userRepository;
        _emailService = emailService;
    }

    public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var notification = new Notification(
            Guid.NewGuid(),
            message.UserId,
            NotificationChannel.InApp,
            message.Type,
            message.Message,
            _dateTimeProvider.UtcNow,
            NotificationDeliveryStatus.Sent);

        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_realTimeDispatcher is not null)
        {
            await _realTimeDispatcher.DispatchAsync(notification, cancellationToken);
        }

        if (_emailService is not null && _userRepository is not null)
        {
            var user = await _userRepository.GetByIdAsync(message.UserId, cancellationToken);
            if (user is not null && !string.IsNullOrWhiteSpace(user.Email))
            {
                var subject = BuildSubject(message.Type);
                var html = BuildHtmlBody(user.Name, subject, message.Message);
                await _emailService.SendEmailAsync(
                    new EmailDispatchRequest(user.Email, user.Name, subject, html),
                    cancellationToken);
            }
        }
    }

    private static string BuildSubject(NotificationType type) => type switch
    {
        NotificationType.AccountVerification => "FoodBridge — Account Verification Update",
        NotificationType.AccountStatusChanged => "FoodBridge — Account Status Update",
        NotificationType.DonationPublished => "FoodBridge — Donation Published",
        NotificationType.DonationUpdated => "FoodBridge — Donation Updated",
        NotificationType.DonationExpiring => "FoodBridge — Donation Expiry Notice",
        NotificationType.DonationCancelled => "FoodBridge — Donation Cancelled",
        NotificationType.RequestSubmitted => "FoodBridge — New Donation Request",
        NotificationType.RequestAccepted => "FoodBridge — Request Accepted",
        NotificationType.RequestPartiallyAccepted => "FoodBridge — Request Partially Accepted",
        NotificationType.RequestDeclined => "FoodBridge — Request Declined",
        NotificationType.RequestCancelled => "FoodBridge — Request Cancelled",
        NotificationType.PickupReminder => "FoodBridge — Upcoming Pickup Reminder",
        NotificationType.HandoverConfirmed => "FoodBridge — Handover Completed",
        NotificationType.DiscrepancyReported => "FoodBridge — Pickup Discrepancy Reported",
        NotificationType.NoShowRecorded => "FoodBridge — Pickup No-Show Recorded",
        NotificationType.WaitlistOffer => "FoodBridge — Waitlist Quantity Available",
        NotificationType.ComplaintSubmitted => "FoodBridge — Complaint Received",
        NotificationType.ComplaintResolved => "FoodBridge — Complaint Resolution Update",
        _ => "FoodBridge — Notification"
    };

    private static string BuildHtmlBody(string userName, string subject, string bodyText)
    {
        var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(userName) ? "there" : userName);
        var safeSubject = WebUtility.HtmlEncode(subject);
        var safeBody = WebUtility.HtmlEncode(bodyText);

        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;">
              <div style="background:#1b4d3e;color:#ffffff;padding:18px 24px;">
                <h2 style="margin:0;font-size:18px;">FoodBridge</h2>
                <p style="margin:4px 0 0;font-size:13px;opacity:0.9;">{safeSubject}</p>
              </div>
              <div style="padding:24px;background:#ffffff;color:#0f172a;line-height:1.6;">
                <p style="margin:0 0 12px;">Hi {safeName},</p>
                <p style="margin:0 0 16px;">{safeBody}</p>
                <hr style="border:none;border-top:1px solid #e2e8f0;margin:20px 0;" />
                <p style="margin:0;font-size:12px;color:#64748b;">This automated email was sent by FoodBridge.</p>
              </div>
            </div>
            """;
    }
}
