using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;

namespace FoodBridge.Application.Features.DonationImages;

public sealed class DonationImageService : IDonationImageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly IDonorRepository _donorRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationImageRepository _imageRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public DonationImageService(
        IDonorRepository donorRepository,
        IDonationRepository donationRepository,
        IDonationImageRepository imageRepository,
        IFileStorageService fileStorageService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _donorRepository = donorRepository;
        _donationRepository = donationRepository;
        _imageRepository = imageRepository;
        _fileStorageService = fileStorageService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<DonationImageDto> UploadAsync(
        Guid userId,
        Guid donationId,
        string originalFileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);
        var donation = await _donationRepository.GetByIdAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        if (donation.DonorId != donor.DonorId)
            throw new ForbiddenException("You can only upload images for your own donations.");

        if (sizeBytes <= 0 || sizeBytes > MaxFileSizeBytes)
            throw new ValidationException("Image size must be between 1 byte and 5 MB.");

        var ext = Path.GetExtension(originalFileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            throw new ValidationException("Only .jpg, .jpeg, .png, and .webp image files are allowed.");
        if (!AllowedContentTypes.Contains(contentType))
            throw new ValidationException("Unsupported image content type.");

        await ValidateImageSignatureAsync(content, ext, cancellationToken);
        content.Position = 0;

        var safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var storagePath = await _fileStorageService.SaveAsync(content, safeFileName, cancellationToken);

        var image = new DonationImage(
            Guid.NewGuid(),
            donationId,
            Path.GetFileName(originalFileName),
            contentType,
            sizeBytes,
            storagePath,
            _dateTimeProvider.UtcNow);

        await _imageRepository.AddAsync(image, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(image);
    }

    public async Task<IReadOnlyList<DonationImageDto>> GetByDonationIdAsync(
        Guid donationId,
        CancellationToken cancellationToken = default)
    {
        var images = await _imageRepository.GetByDonationIdAsync(donationId, cancellationToken);
        return images.Select(MapToDto).ToList();
    }

    public async Task<DonationImageFileResult> DownloadAsync(
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        var image = await _imageRepository.GetByIdAsync(imageId, cancellationToken)
            ?? throw new NotFoundException("DonationImage", imageId);

        var stream = await _fileStorageService.OpenReadAsync(image.StoragePath, cancellationToken);
        return new DonationImageFileResult(stream, image.ContentType, image.FileName);
    }

    public async Task DeleteAsync(Guid userId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);
        var image = await _imageRepository.GetByIdAsync(imageId, cancellationToken)
            ?? throw new NotFoundException("DonationImage", imageId);
        var donation = await _donationRepository.GetByIdAsync(image.DonationId, cancellationToken)
            ?? throw new NotFoundException("Donation", image.DonationId);

        if (donation.DonorId != donor.DonorId)
            throw new ForbiddenException("You do not own this donation image.");

        _imageRepository.Remove(image);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _fileStorageService.DeleteIfExistsAsync(image.StoragePath, cancellationToken);
    }

    private static async Task ValidateImageSignatureAsync(Stream stream, string ext, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (read < 4)
            throw new ValidationException("Invalid or empty image file.");

        var isJpeg = ext is ".jpg" or ".jpeg" && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = ext == ".png" && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = ext == ".webp" && read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                     && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        if (!isJpeg && !isPng && !isWebp)
            throw new ValidationException("File contents do not match the declared image format.");
    }

    private static DonationImageDto MapToDto(DonationImage image) =>
        new(image.ImageId, image.DonationId, image.FileName, image.ContentType, image.SizeBytes, image.UploadedAt);
}
