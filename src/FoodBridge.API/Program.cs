using FoodBridge.API.Extensions;
using FoodBridge.API.Hubs;
using FoodBridge.API.Middleware;
using FoodBridge.Infrastructure;
using FoodBridge.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:4200", "https://localhost:4200"];

    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseMiddleware<ObservabilityAndSecurityMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("FrontendCors");
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    await DevelopmentAdminSeeder.SeedDefaultAdminAsync(app.Services);
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "FoodBridge API v1");
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapGet("/health", async (ApplicationDbContext dbContext, CancellationToken cancellationToken) =>
{
    var dbHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
    return dbHealthy
        ? Results.Ok(new { Status = "Healthy", Database = "Connected" })
        : Results.Json(new { Status = "Unhealthy", Database = "Disconnected" }, statusCode: StatusCodes.Status503ServiceUnavailable);
}).WithName("HealthCheck");

app.Run();
