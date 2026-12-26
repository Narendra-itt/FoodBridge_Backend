namespace FoodBridge.Application.Features.DonationImages;

public sealed record DonationImageDto(
    Guid ImageId,
    Guid DonationId,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt);

public sealed record DonationImageFileResult(
    Stream Content,
    string ContentType,
    string FileName);
