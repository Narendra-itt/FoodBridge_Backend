using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Features.Donors;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Recipients;

public sealed class RecipientService : IRecipientService
{
    private readonly IUserRepository _userRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RecipientService(
        IUserRepository userRepository,
        IRecipientRepository recipientRepository,
        ILocationRepository locationRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _recipientRepository = recipientRepository;
        _locationRepository = locationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<RecipientProfileDto> CreateProfileAsync(
        Guid userId,
        CreateRecipientProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.Role != UserRole.RecipientOrganization)
            throw new ForbiddenException("Only RecipientOrganization accounts can create a recipient profile.");

        if (await _recipientRepository.GetByUserIdAsync(userId, cancellationToken) is not null)
            throw new ConflictException("Recipient profile already exists for this user.");

        var recipient = new RecipientOrganization(
            Guid.NewGuid(),
            userId,
            request.OrganizationName,
            request.Capacity,
            request.ServiceRadiusKm,
            request.CollectionCapability);

        var location = new Location(
            Guid.NewGuid(),
            LocationOwnerType.RecipientOrganization,
            recipient.RecipientId,
            request.Address,
            request.Latitude,
            request.Longitude);

        await _recipientRepository.AddAsync(recipient, cancellationToken);
        await _locationRepository.AddAsync(location, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(recipient, [location]);
    }

    public async Task<RecipientProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        var locations = await _locationRepository.GetByOwnerAsync(
            LocationOwnerType.RecipientOrganization,
            recipient.RecipientId,
            cancellationToken);

        return MapToDto(recipient, locations);
    }

    public async Task<RecipientProfileDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateRecipientProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", userId);

        recipient.UpdateProfile(
            request.OrganizationName,
            request.Capacity,
            request.ServiceRadiusKm,
            request.CollectionCapability);

        if (!string.IsNullOrWhiteSpace(request.Address) && request.Latitude.HasValue && request.Longitude.HasValue)
        {
            if (request.PrimaryLocationId.HasValue)
            {
                var location = await _locationRepository.GetByIdAsync(request.PrimaryLocationId.Value, cancellationToken)
                    ?? throw new NotFoundException("Location", request.PrimaryLocationId.Value);

                if (location.OwnerType != LocationOwnerType.RecipientOrganization || location.OwnerId != recipient.RecipientId)
                    throw new ForbiddenException("You do not own the specified location.");

                location.Update(request.Address, request.Latitude.Value, request.Longitude.Value);
            }
            else
            {
                var newLocation = new Location(
                    Guid.NewGuid(),
                    LocationOwnerType.RecipientOrganization,
                    recipient.RecipientId,
                    request.Address,
                    request.Latitude.Value,
                    request.Longitude.Value);

                await _locationRepository.AddAsync(newLocation, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var locations = await _locationRepository.GetByOwnerAsync(
            LocationOwnerType.RecipientOrganization,
            recipient.RecipientId,
            cancellationToken);

        return MapToDto(recipient, locations);
    }

    private static RecipientProfileDto MapToDto(RecipientOrganization recipient, IReadOnlyList<Location> locations) =>
        new(
            recipient.RecipientId,
            recipient.UserId,
            recipient.OrganizationName,
            recipient.Capacity,
            recipient.ServiceRadiusKm,
            recipient.CollectionCapability,
            recipient.VerificationStatus,
            recipient.RejectionReason,
            locations.Select(l => new LocationDto(l.LocationId, l.Address, l.Latitude, l.Longitude)).ToList());
}
