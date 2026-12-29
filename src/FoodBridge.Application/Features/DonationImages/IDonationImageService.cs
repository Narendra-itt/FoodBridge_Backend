using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.DonationImages;

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream content, string safeFileName, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default);
    Task DeleteIfExistsAsync(string storagePath, CancellationToken cancellationToken = default);
}

public interface IDonationImageService
{
    Task<DonationImageDto> UploadAsync(
        Guid userId,
        Guid donationId,
        string originalFileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DonationImageDto>> GetByDonationIdAsync(
        Guid userId,
        UserRole userRole,
        Guid donationId,
        CancellationToken cancellationToken = default);

    Task<DonationImageFileResult> DownloadAsync(
        Guid userId,
        UserRole userRole,
        Guid imageId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid userId, Guid imageId, CancellationToken cancellationToken = default);
}
