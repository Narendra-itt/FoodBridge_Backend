using FoodBridge.Application.Features.Analytics;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Infrastructure.BackgroundJobs;
using FoodBridge.Infrastructure.Notifications;
using FoodBridge.Infrastructure.Persistence;
using FoodBridge.Infrastructure.Repositories;
using FoodBridge.Infrastructure.Security;
using FoodBridge.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBridge.Infrastructure;

public static class DependencyInjection
{
    private const string DefaultConnectionName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(DefaultConnectionName);

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                $"Connection string '{DefaultConnectionName}' is not configured. Set it in appsettings.Local.json or environment secrets.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        services.Configure<JwtSettings>(options =>
        {
            options.Issuer = jwtSection[nameof(JwtSettings.Issuer)] ?? string.Empty;
            options.Audience = jwtSection[nameof(JwtSettings.Audience)] ?? string.Empty;
            options.SecretKey = jwtSection[nameof(JwtSettings.SecretKey)] ?? string.Empty;
            if (int.TryParse(jwtSection[nameof(JwtSettings.AccessTokenMinutes)], out var minutes))
                options.AccessTokenMinutes = minutes;
        });

        var impactSection = configuration.GetSection(ImpactEstimationOptions.SectionName);
        services.Configure<ImpactEstimationOptions>(options =>
        {
            if (decimal.TryParse(impactSection[nameof(ImpactEstimationOptions.MealsPerUnit)], out var meals))
                options.MealsPerUnit = meals;
            if (decimal.TryParse(impactSection[nameof(ImpactEstimationOptions.Co2KgPerUnit)], out var co2))
                options.Co2KgPerUnit = co2;
        });

        var brevoSection = configuration.GetSection(BrevoSettings.SectionName);
        services.Configure<BrevoSettings>(options =>
        {
            var configuredKey = brevoSection[nameof(BrevoSettings.ApiKey)];
            var envKey = Environment.GetEnvironmentVariable("BREVO_API_KEY");
            options.ApiKey = !string.IsNullOrWhiteSpace(envKey)
                ? envKey
                : configuredKey ?? string.Empty;
            options.SenderEmail = brevoSection[nameof(BrevoSettings.SenderEmail)] ?? options.SenderEmail;
            options.SenderName = brevoSection[nameof(BrevoSettings.SenderName)] ?? options.SenderName;
            options.ApiBaseUrl = brevoSection[nameof(BrevoSettings.ApiBaseUrl)] ?? options.ApiBaseUrl;
            if (bool.TryParse(brevoSection[nameof(BrevoSettings.Enabled)], out var enabled))
                options.Enabled = enabled;
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IEmailOtpRepository, EmailOtpRepository>();
        services.AddScoped<IDonorRepository, DonorRepository>();
        services.AddScoped<IRecipientRepository, RecipientRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<IDonationRepository, DonationRepository>();
        services.AddScoped<IDonationRequestRepository, DonationRequestRepository>();
        services.AddScoped<IPickupRepository, PickupRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IFoodSafetyPolicyRepository, FoodSafetyPolicyRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IComplaintRepository, ComplaintRepository>();
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        services.AddScoped<IMatchingConfigurationRepository, MatchingConfigurationRepository>();
        services.AddScoped<IDonationImageRepository, DonationImageRepository>();

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IGeospatialService, HaversineGeospatialService>();
        services.AddSingleton<FoodBridge.Application.Features.DonationImages.IFileStorageService, LocalFileStorageService>();
        services.AddScoped<INotificationService, InAppNotificationService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<FoodBridge.Application.Features.Reliability.IReliabilityScoreService, ReliabilityScoreService>();

        services.AddHostedService<ExpiryAndReminderBackgroundService>();

        return services;
    }
}
