using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FoodBridge.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodBridge.Infrastructure.Notifications;

public sealed class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly BrevoSettings _settings;
    private readonly ILogger<BrevoEmailService> _logger;

    public BrevoEmailService(
        HttpClient httpClient,
        IOptions<BrevoSettings> settings,
        ILogger<BrevoEmailService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(EmailDispatchRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ToEmail))
            return false;

        if (!_settings.Enabled || IsPlaceholderKey(_settings.ApiKey))
        {
            _logger.LogWarning(
                "Brevo email skipped (API key not configured or disabled). Target={Email}, Subject={Subject}",
                request.ToEmail,
                request.Subject);
            return false;
        }

        try
        {
            var endpoint = $"{_settings.ApiBaseUrl.TrimEnd('/')}/smtp/email";
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
            httpRequest.Headers.TryAddWithoutValidation("api-key", _settings.ApiKey);
            httpRequest.Content = JsonContent.Create(new BrevoSmtpEmailPayload(
                new BrevoContact(_settings.SenderName, _settings.SenderEmail),
                [new BrevoContact(string.IsNullOrWhiteSpace(request.ToName) ? request.ToEmail : request.ToName, request.ToEmail)],
                request.Subject,
                request.HtmlBody));

            using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Brevo email dispatched to {Email} with subject '{Subject}'.", request.ToEmail, request.Subject);
                return true;
            }

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning(
                "Brevo API returned status {StatusCode} for {Email}: {Error}",
                (int)response.StatusCode,
                request.ToEmail,
                errorBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to dispatch Brevo email to {Email} with subject '{Subject}'.", request.ToEmail, request.Subject);
            return false;
        }
    }

    private static bool IsPlaceholderKey(string? key) =>
        string.IsNullOrWhiteSpace(key)
        || key.StartsWith('<')
        || key.Contains("example", StringComparison.OrdinalIgnoreCase)
        || key.Contains("replace", StringComparison.OrdinalIgnoreCase);

    private sealed record BrevoSmtpEmailPayload(
        [property: JsonPropertyName("sender")] BrevoContact Sender,
        [property: JsonPropertyName("to")] IReadOnlyList<BrevoContact> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("htmlContent")] string HtmlContent);

    private sealed record BrevoContact(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("email")] string Email);
}
