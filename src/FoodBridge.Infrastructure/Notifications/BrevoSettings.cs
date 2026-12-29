namespace FoodBridge.Infrastructure.Notifications;

public sealed class BrevoSettings
{
    public const string SectionName = "Brevo";

    public string ApiKey { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = "noreply@foodbridge.org";
    public string SenderName { get; set; } = "FoodBridge";
    public string ApiBaseUrl { get; set; } = "https://api.brevo.com/v3";
    public bool Enabled { get; set; } = true;
}
