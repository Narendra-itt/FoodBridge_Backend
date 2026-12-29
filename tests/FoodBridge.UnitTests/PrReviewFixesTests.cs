using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.DonationImages;
using FoodBridge.Application.Features.Pickups;
using FoodBridge.Application.Features.Reports;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.UnitTests;

public class PrReviewFixesTests
{
    [Fact]
    public async Task PickupService_TwoRecipients_DoesNotMarkDonationCompletedUntilBothCollect()
    {
        var now = DateTimeOffset.UtcNow;
        var donorUserId = Guid.NewGuid();
        var donorId = Guid.NewGuid();
        var donor = new Donor(donorId, donorUserId, "Donor Bistro", VerificationStatus.Approved);

        var recAUserId = Guid.NewGuid();
        var recAId = Guid.NewGuid();
        var recA = new RecipientOrganization(recAId, recAUserId, "NGO A", 100, 10m, "SelfPickup", VerificationStatus.Approved);

        var recBUserId = Guid.NewGuid();
        var recBId = Guid.NewGuid();
        var recB = new RecipientOrganization(recBId, recBUserId, "NGO B", 100, 10m, "SelfPickup", VerificationStatus.Approved);

        var donationId = Guid.NewGuid();
        var donation = new Donation(
            donationId,
            donorId,
            Guid.NewGuid(),
            "Cooked Rice",
            "PreparedMeal",
            "Veg",
            100m,
            "meals",
            now.AddMinutes(-10),
            now.AddHours(4),
            now,
            now.AddHours(2),
            status: DonationStatus.FullyReserved);

        var reqA = new DonationRequest(Guid.NewGuid(), donationId, recAId, 50m, now.AddMinutes(30), now);
        reqA.Accept(50m);
        var reqB = new DonationRequest(Guid.NewGuid(), donationId, recBId, 50m, now.AddMinutes(45), now);
        reqB.Accept(50m);

        var requests = new List<DonationRequest> { reqA, reqB };
        var pickups = new List<Pickup>();

        var service = new PickupService(
            new FakeDonorRepo(donor),
            new FakeRecipientRepo(recA, recB),
            new FakeDonationRepo(donation),
            new FakeRequestRepo(requests),
            new FakePickupRepo(pickups),
            new NoOpNotificationService(),
            new NoOpAuditService(),
            new FixedDateTimeProvider(now.AddMinutes(10)),
            new NoOpUnitOfWork());

        await service.ConfirmDonorHandoverAsync(donorUserId, reqA.RequestId, new ConfirmHandoverRequest(50m));
        await service.ConfirmRecipientHandoverAsync(recAUserId, reqA.RequestId, new ConfirmHandoverRequest(50m));

        Assert.Equal(DonationRequestStatus.Completed, reqA.Status);
        Assert.Equal(DonationRequestStatus.Accepted, reqB.Status);
        Assert.NotEqual(DonationStatus.Completed, donation.Status);

        await service.ConfirmDonorHandoverAsync(donorUserId, reqB.RequestId, new ConfirmHandoverRequest(50m));
        await service.ConfirmRecipientHandoverAsync(recBUserId, reqB.RequestId, new ConfirmHandoverRequest(50m));

        Assert.Equal(DonationRequestStatus.Completed, reqB.Status);
        Assert.Equal(DonationStatus.Completed, donation.Status);
    }

    [Fact]
    public async Task ReportService_ExportDonationsCsv_SanitizesFormulasAndExportsMoreThan100Rows()
    {
        var now = DateTimeOffset.UtcNow;
        var donorId = Guid.NewGuid();
        var donations = Enumerable.Range(1, 150)
            .Select(i => new Donation(
                Guid.NewGuid(),
                donorId,
                Guid.NewGuid(),
                i == 1 ? "=HYPERLINK(\"http://evil\",\"click\")" : $"Meal {i}",
                "PreparedMeal",
                "Veg",
                10m,
                "meals",
                now.AddMinutes(-10),
                now.AddHours(4),
                now,
                now.AddHours(2),
                status: DonationStatus.Available))
            .ToList();

        var service = new ReportService(
            new FakeDonorRepo(null),
            new FakeRecipientRepo(),
            new FakeDonationRepo(donations.ToArray()),
            new FakeRequestRepo([]));

        var csv = await service.ExportDonationsCsvAsync(Guid.NewGuid(), UserRole.Admin, new ReportFilterQuery());
        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(151, lines.Length); // 1 header + 150 data rows
        Assert.Contains("\"'=HYPERLINK(", lines[1]);
    }

    [Fact]
    public async Task DonationImageService_UppercaseJpg_Succeeds_AndPendingRecipientDownloadThrowsForbidden()
    {
        var now = DateTimeOffset.UtcNow;
        var donorUserId = Guid.NewGuid();
        var donorId = Guid.NewGuid();
        var donor = new Donor(donorId, donorUserId, "Donor Kitchen", VerificationStatus.Approved);
        var donationId = Guid.NewGuid();
        var donation = new Donation(
            donationId,
            donorId,
            Guid.NewGuid(),
            "Bread",
            "Bakery",
            "Veg",
            10m,
            "loaves",
            now.AddMinutes(-5),
            now.AddHours(4),
            now,
            now.AddHours(2),
            status: DonationStatus.Available);

        var pendingUserId = Guid.NewGuid();
        var pendingUser = new User(pendingUserId, "Pending", "pending@ngo.org", "hash", UserRole.RecipientOrganization, AccountStatus.PendingVerification, now);
        var pendingRecipient = new RecipientOrganization(Guid.NewGuid(), pendingUserId, "Pending NGO", 50, 10m);

        var images = new List<DonationImage>();
        var service = new DonationImageService(
            new FakeDonorRepo(donor),
            new FakeUserRepo(pendingUser),
            new FakeRecipientRepo(pendingRecipient),
            new FakeDonationRepo(donation),
            new FakeDonationImageRepo(images),
            new InMemoryFileStorage(),
            new FixedDateTimeProvider(now),
            new NoOpUnitOfWork());

        using var ms = new MemoryStream(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 });
        var uploaded = await service.UploadAsync(donorUserId, donationId, "PHOTO.JPG", "image/jpeg", ms.Length, ms);

        Assert.Equal("PHOTO.JPG", uploaded.FileName);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.DownloadAsync(pendingUserId, UserRole.RecipientOrganization, uploaded.ImageId));
    }

    [Fact]
    public void WaitlistEntry_MarkAccepted_TransitionsFromOfferedToAccepted()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new WaitlistEntry(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, 1, now);
        entry.MarkOffered(now.AddMinutes(15));
        entry.MarkAccepted();

        Assert.Equal(WaitlistStatus.Accepted, entry.Status);
    }

    private sealed class FixedDateTimeProvider(DateTimeOffset now) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private sealed class NoOpUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default) => action(cancellationToken);
        public Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default) => action(cancellationToken);
    }

    private sealed class NoOpNotificationService : INotificationService
    {
        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class NoOpAuditService : IAuditService
    {
        public Task LogAsync(Guid? actorUserId, string entityType, Guid entityId, string action, object? beforeState, object? afterState, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeUserRepo(params User[] users) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(users.FirstOrDefault(u => u.UserId == userId));
        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => Task.FromResult(users.FirstOrDefault(u => u.Email == email));
        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) => Task.FromResult(users.Any(u => u.Email == email));
        public Task<IReadOnlyList<User>> GetAllAsync(UserRole? role, AccountStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<User>>(users);
        public Task<int> CountAllAsync(UserRole? role, AccountStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(users.Length);
        public Task AddAsync(User user, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeDonorRepo(Donor? donor) : IDonorRepository
    {
        public Task<Donor?> GetByIdAsync(Guid donorId, CancellationToken cancellationToken = default) => Task.FromResult(donor?.DonorId == donorId ? donor : null);
        public Task<Donor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(donor?.UserId == userId ? donor : null);
        public Task<IReadOnlyList<Donor>> GetPendingVerificationAsync(int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donor>>([]);
        public Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<IReadOnlyList<Donor>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donor>>(donor is null ? [] : [donor]);
        public Task AddAsync(Donor d, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeRecipientRepo(params RecipientOrganization[] recipients) : IRecipientRepository
    {
        public Task<RecipientOrganization?> GetByIdAsync(Guid recipientId, CancellationToken cancellationToken = default) => Task.FromResult(recipients.FirstOrDefault(r => r.RecipientId == recipientId));
        public Task<RecipientOrganization?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(recipients.FirstOrDefault(r => r.UserId == userId));
        public Task<IReadOnlyList<RecipientOrganization>> GetPendingVerificationAsync(int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RecipientOrganization>>([]);
        public Task<int> CountPendingVerificationAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<IReadOnlyList<RecipientOrganization>> GetVerifiedActiveAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RecipientOrganization>>(recipients);
        public Task AddAsync(RecipientOrganization r, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeDonationRepo(params Donation[] donations) : IDonationRepository
    {
        public Task<Donation?> GetByIdAsync(Guid donationId, CancellationToken cancellationToken = default) => Task.FromResult(donations.FirstOrDefault(d => d.DonationId == donationId));
        public Task<Donation?> GetByIdWithDetailsAsync(Guid donationId, CancellationToken cancellationToken = default) => Task.FromResult(donations.FirstOrDefault(d => d.DonationId == donationId));
        public Task<IReadOnlyList<Donation>> GetByDonorIdAsync(Guid donorId, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donation>>(donations);
        public Task<int> CountByDonorIdAsync(Guid donorId, CancellationToken cancellationToken = default) => Task.FromResult(donations.Length);
        public Task<IReadOnlyList<Donation>> GetDiscoverableAsync(string? category, string? dietType, decimal? minQuantity, DateTimeOffset utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donation>>(donations);
        public Task<IReadOnlyList<Donation>> GetExpirableAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donation>>([]);
        public Task<IReadOnlyList<Donation>> GetAllAsync(DonationStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donation>>(donations);
        public Task<int> CountAllAsync(DonationStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(donations.Length);
        public Task<IReadOnlyList<Donation>> GetForReportAsync(Guid? donorId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Donation>>(donations);
        public Task AddAsync(Donation d, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(Donation donation) { }
    }

    private sealed class FakeRequestRepo(List<DonationRequest> requests) : IDonationRequestRepository
    {
        public Task<DonationRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default) => Task.FromResult(requests.FirstOrDefault(r => r.RequestId == requestId));
        public Task<DonationRequest?> GetByIdWithDetailsAsync(Guid requestId, CancellationToken cancellationToken = default) => Task.FromResult(requests.FirstOrDefault(r => r.RequestId == requestId));
        public Task<decimal> GetActiveReservedQuantityAsync(Guid donationId, CancellationToken cancellationToken = default)
        {
            var active = requests.Where(r => r.DonationId == donationId && r.IsActiveReservation).Sum(r => r.ApprovedQuantity ?? 0m);
            var completed = requests.Where(r => r.DonationId == donationId && r.Status == DonationRequestStatus.Completed).Sum(r => r.ActualQuantity ?? r.ApprovedQuantity ?? 0m);
            return Task.FromResult(active + completed);
        }
        public Task<IReadOnlyList<DonationRequest>> GetByDonationIdAsync(Guid donationId, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>(requests.Where(r => r.DonationId == donationId).ToList());
        public Task<int> CountByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) => Task.FromResult(requests.Count(r => r.DonationId == donationId));
        public Task<IReadOnlyList<DonationRequest>> GetByRecipientIdAsync(Guid recipientId, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>(requests.Where(r => r.RecipientId == recipientId).ToList());
        public Task<int> CountByRecipientIdAsync(Guid recipientId, CancellationToken cancellationToken = default) => Task.FromResult(requests.Count(r => r.RecipientId == recipientId));
        public Task<IReadOnlyList<DonationRequest>> GetActiveByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>(requests.Where(r => r.DonationId == donationId && r.IsActiveReservation).ToList());
        public Task<IReadOnlyList<DonationRequest>> GetPendingExpiredAsync(DateTimeOffset utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>([]);
        public Task<IReadOnlyList<DonationRequest>> GetUpcomingPickupsAsync(DateTimeOffset utcNow, DateTimeOffset remindBefore, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>([]);
        public Task<IReadOnlyList<DonationRequest>> GetCompletedForImpactAsync(Guid? donorId, Guid? recipientId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationRequest>>([]);
        public Task AddAsync(DonationRequest r, CancellationToken cancellationToken = default) { requests.Add(r); return Task.CompletedTask; }
    }

    private sealed class FakePickupRepo(List<Pickup> pickups) : IPickupRepository
    {
        public Task<Pickup?> GetByRequestIdAsync(Guid requestId, CancellationToken cancellationToken = default) => Task.FromResult(pickups.FirstOrDefault(p => p.RequestId == requestId));
        public Task AddAsync(Pickup pickup, CancellationToken cancellationToken = default) { pickups.Add(pickup); return Task.CompletedTask; }
    }

    private sealed class FakeDonationImageRepo(List<DonationImage> images) : IDonationImageRepository
    {
        public Task<DonationImage?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken = default) => Task.FromResult(images.FirstOrDefault(i => i.ImageId == imageId));
        public Task<IReadOnlyList<DonationImage>> GetByDonationIdAsync(Guid donationId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DonationImage>>(images.Where(i => i.DonationId == donationId).ToList());
        public Task AddAsync(DonationImage image, CancellationToken cancellationToken = default) { images.Add(image); return Task.CompletedTask; }
        public void Remove(DonationImage image) => images.Remove(image);
    }

    private sealed class InMemoryFileStorage : IFileStorageService
    {
        public Task<string> SaveAsync(Stream content, string safeFileName, CancellationToken cancellationToken = default) => Task.FromResult(safeFileName);
        public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default) => Task.FromResult<Stream>(new MemoryStream([1, 2, 3]));
        public Task DeleteIfExistsAsync(string storagePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
