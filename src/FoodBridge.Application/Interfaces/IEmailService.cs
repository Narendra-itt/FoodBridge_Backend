namespace FoodBridge.Application.Interfaces;

public sealed record EmailDispatchRequest(
    string ToEmail,
    string ToName,
    string Subject,
    string HtmlBody);

public interface IEmailService
{
    Task<bool> SendEmailAsync(EmailDispatchRequest request, CancellationToken cancellationToken = default);
}
