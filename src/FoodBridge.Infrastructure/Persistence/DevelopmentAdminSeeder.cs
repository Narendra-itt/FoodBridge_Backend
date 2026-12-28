using FoodBridge.Application.Interfaces;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBridge.Infrastructure.Persistence;

public static class DevelopmentAdminSeeder
{
    public static async Task SeedDefaultAdminAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var hasAdmin = await dbContext.Users.AnyAsync(u => u.Role == UserRole.Admin);
        if (hasAdmin)
            return;

        var adminUser = new User(
            Guid.NewGuid(),
            "Platform Administrator",
            "admin@foodbridge.local",
            passwordHasher.Hash("Admin@12345!"),
            UserRole.Admin,
            AccountStatus.Active,
            dateTimeProvider.UtcNow);

        await dbContext.Users.AddAsync(adminUser);
        await dbContext.SaveChangesAsync();
    }
}
