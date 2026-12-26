namespace FoodBridge.Domain.Entities;

/// <summary>
/// Metadata for an uploaded donation image stored outside the application source tree.
/// </summary>
public class DonationImage
{
    protected DonationImage()
    {
        FileName = string.Empty;
        ContentType = string.Empty;
        StoragePath = string.Empty;
    }

    public DonationImage(
        Guid imageId,
        Guid donationId,
        string fileName,
        string contentType,
        long sizeBytes,
        string storagePath,
        DateTimeOffset uploadedAt)
    {
        if (imageId == Guid.Empty)
            throw new ArgumentException("Image ID cannot be empty.", nameof(imageId));
        if (donationId == Guid.Empty)
            throw new ArgumentException("Donation ID cannot be empty.", nameof(donationId));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));
        if (string.IsNullOrWhiteSpace(contentType))
            throw new ArgumentException("Content type is required.", nameof(contentType));
        if (sizeBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "File size must be positive.");
        if (string.IsNullOrWhiteSpace(storagePath))
            throw new ArgumentException("Storage path is required.", nameof(storagePath));

        ImageId = imageId;
        DonationId = donationId;
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        SizeBytes = sizeBytes;
        StoragePath = storagePath.Trim();
        UploadedAt = uploadedAt;
    }

    public Guid ImageId { get; private set; }
    public Guid DonationId { get; private set; }
    public string FileName { get; private set; }
    public string ContentType { get; private set; }
    public long SizeBytes { get; private set; }
    public string StoragePath { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }

    public Donation Donation { get; private set; } = null!;
}
