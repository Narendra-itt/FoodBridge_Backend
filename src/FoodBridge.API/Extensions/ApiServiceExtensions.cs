using System.Text;
using System.Threading.RateLimiting;
using FoodBridge.API.Hubs;
using FoodBridge.Application.Features.Admin;
using FoodBridge.Application.Features.Authentication;
using FoodBridge.Application.Features.Complaints;
using FoodBridge.Application.Features.DonationImages;
using FoodBridge.Application.Features.DonationRequests;
using FoodBridge.Application.Features.Donations;
using FoodBridge.Application.Features.Donors;
using FoodBridge.Application.Features.Feedback;
using FoodBridge.Application.Features.Matching;
using FoodBridge.Application.Features.Notifications;
using FoodBridge.Application.Features.Pickups;
using FoodBridge.Application.Features.Recipients;
using FoodBridge.Application.Features.Reports;
using FoodBridge.Application.Features.Users;
using FoodBridge.Application.Features.Waitlists;
using FoodBridge.Application.Interfaces;
using FoodBridge.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace FoodBridge.API.Extensions;

public static class ApiServiceExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, HttpCurrentUserService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IDonorService, DonorService>();
        services.AddScoped<IRecipientService, RecipientService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IDonationService, DonationService>();
        services.AddScoped<IDonationRequestService, DonationRequestService>();
        services.AddScoped<IPickupService, PickupService>();
        services.AddScoped<INotificationQueryService, NotificationQueryService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IComplaintService, ComplaintService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<IMatchingService, MatchingService>();
        services.AddScoped<IWaitlistService, WaitlistService>();
        services.AddScoped<IDonationImageService, DonationImageService>();
        services.AddScoped<IRealTimeNotificationDispatcher, SignalRNotificationDispatcher>();
        services.AddHttpClient<IEmailService, FoodBridge.Infrastructure.Notifications.BrevoEmailService>();

        services.AddSignalR();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("auth", limiter =>
            {
                limiter.PermitLimit = 20;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
        });

        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

        if (!string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;
                            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/notifications"))
                            {
                                context.Token = accessToken;
                            }
                            return Task.CompletedTask;
                        }
                    };
                });
        }
        else
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();
        }

        services.AddAuthorization();
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FoodBridge API",
                Version = "v1",
                Description = "Food Rescue and Donation Management Platform API."
            });
        });

        return services;
    }
}
