using FoodBridge.Application.Features.DonationImages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace FoodBridge.Infrastructure.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootDirectory;

    public LocalFileStorageService(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:UploadsPath"];
        _rootDirectory = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "storage", "uploads"))
            : Path.GetFullPath(configuredPath);

        Directory.CreateDirectory(_rootDirectory);
    }

    public async Task<string> SaveAsync(Stream content, string safeFileName, CancellationToken cancellationToken = default)
    {
        var targetPath = Path.GetFullPath(Path.Combine(_rootDirectory, safeFileName));
        if (!targetPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage path.");

        await using var fileStream = new FileStream(targetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, cancellationToken);
        return safeFileName;
    }

    public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storagePath));
        if (!fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            throw new FileNotFoundException("Stored image could not be found.", storagePath);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public Task DeleteIfExistsAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storagePath));
        if (fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}
