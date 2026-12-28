using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core database context for FoodBridge.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Donor> Donors => Set<Donor>();
    public DbSet<RecipientOrganization> RecipientOrganizations => Set<RecipientOrganization>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<DonationRequest> DonationRequests => Set<DonationRequest>();
    public DbSet<Pickup> Pickups => Set<Pickup>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<FoodSafetyPolicy> FoodSafetyPolicies => Set<FoodSafetyPolicy>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<MatchingConfiguration> MatchingConfigurations => Set<MatchingConfiguration>();
    public DbSet<DonationImage> DonationImages => Set<DonationImage>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<ReliabilityAppeal> ReliabilityAppeals => Set<ReliabilityAppeal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureAuditLogsAreAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureAuditLogsAreAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureAuditLogsAreAppendOnly()
    {
        var hasMutatedAuditLog = ChangeTracker.Entries<AuditLog>()
            .Any(entry => entry.State is EntityState.Modified or EntityState.Deleted);

        if (hasMutatedAuditLog)
            throw new InvalidOperationException("AuditLog records are append-only and cannot be modified or deleted.");
    }
}
