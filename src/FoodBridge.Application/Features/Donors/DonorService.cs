using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Donors;

public sealed class DonorService : IDonorService
{
    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DonorService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        ILocationRepository locationRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _locationRepository = locationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DonorProfileDto> CreateProfileAsync(
        Guid userId,
        CreateDonorProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.Role != UserRole.Donor)
            throw new ForbiddenException("Only Donor accounts can create a donor profile.");

        if (await _donorRepository.GetByUserIdAsync(userId, cancellationToken) is not null)
            throw new ConflictException("Donor profile already exists for this user.");

        var donor = new Donor(Guid.NewGuid(), userId, request.BusinessName);
        var location = new Location(
            Guid.NewGuid(),
            LocationOwnerType.Donor,
            donor.DonorId,
            request.Address,
            request.Latitude,
            request.Longitude);

        await _donorRepository.AddAsync(donor, cancellationToken);
        await _locationRepository.AddAsync(location, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donor, [location]);
    }

    public async Task<DonorProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        var locations = await _locationRepository.GetByOwnerAsync(
            LocationOwnerType.Donor,
            donor.DonorId,
            cancellationToken);

        return MapToDto(donor, locations);
    }

    public async Task<DonorProfileDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateDonorProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        donor.UpdateBusinessName(request.BusinessName);

        if (!string.IsNullOrWhiteSpace(request.Address) && request.Latitude.HasValue && request.Longitude.HasValue)
        {
            if (request.PrimaryLocationId.HasValue)
            {
                var location = await _locationRepository.GetByIdAsync(request.PrimaryLocationId.Value, cancellationToken)
                    ?? throw new NotFoundException("Location", request.PrimaryLocationId.Value);

                if (location.OwnerType != LocationOwnerType.Donor || location.OwnerId != donor.DonorId)
                    throw new ForbiddenException("You do not own the specified location.");

                location.Update(request.Address, request.Latitude.Value, request.Longitude.Value);
            }
            else
            {
                var newLocation = new Location(
                    Guid.NewGuid(),
                    LocationOwnerType.Donor,
                    donor.DonorId,
                    request.Address,
                    request.Latitude.Value,
                    request.Longitude.Value);

                await _locationRepository.AddAsync(newLocation, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var locations = await _locationRepository.GetByOwnerAsync(
            LocationOwnerType.Donor,
            donor.DonorId,
            cancellationToken);

        return MapToDto(donor, locations);
    }

    private static DonorProfileDto MapToDto(Donor donor, IReadOnlyList<Location> locations) =>
        new(
            donor.DonorId,
            donor.UserId,
            donor.BusinessName,
            donor.VerificationStatus,
            donor.RejectionReason,
            locations.Select(l => new LocationDto(l.LocationId, l.Address, l.Latitude, l.Longitude)).ToList());
}
