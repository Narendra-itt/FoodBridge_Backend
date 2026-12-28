using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Donations;

public sealed class DonationService : IDonationService
{
    private static readonly TimeSpan ClockSkewTolerance = TimeSpan.FromMinutes(5);

    private readonly IUserRepository _userRepository;
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly IFoodSafetyPolicyRepository _policyRepository;
    private readonly IGeospatialService _geospatialService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IUnitOfWork _unitOfWork;

    public DonationService(
        IUserRepository userRepository,
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        ILocationRepository locationRepository,
        IDonationRepository donationRepository,
        IDonationRequestRepository requestRepository,
        IFoodSafetyPolicyRepository policyRepository,
        IGeospatialService geospatialService,
        INotificationService notificationService,
        IAuditService auditService,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _locationRepository = locationRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
        _policyRepository = policyRepository;
        _geospatialService = geospatialService;
        _notificationService = notificationService;
        _auditService = auditService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<DonationDto> CreateAsync(
        Guid userId,
        CreateDonationRequest request,
        CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        await EnsureLocationOwnedByDonorAsync(request.LocationId, donor.DonorId, cancellationToken);

        var utcNow = _dateTimeProvider.UtcNow;
        var safeUntil = await ComputeAndValidateSafetyWindowAsync(
            request.Category,
            request.PreparedAt,
            request.PickupStart,
            request.PickupDeadline,
            utcNow,
            cancellationToken);

        if (!request.AcknowledgeDuplicate)
        {
            var existing = await _donationRepository.GetByDonorIdAsync(donor.DonorId, 0, int.MaxValue, cancellationToken);
            var startUtc = request.PickupStart.ToUniversalTime();
            var deadlineUtc = request.PickupDeadline.ToUniversalTime();
            var duplicate = existing.FirstOrDefault(d =>
                d.Status is DonationStatus.Draft or DonationStatus.Available or DonationStatus.PartiallyReserved or DonationStatus.FullyReserved or DonationStatus.Paused
                && d.LocationId == request.LocationId
                && string.Equals(d.FoodName, request.FoodName.Trim(), StringComparison.OrdinalIgnoreCase)
                && d.PickupStart < deadlineUtc
                && d.PickupDeadline > startUtc);

            if (duplicate is not null)
                throw new ConflictException($"DUPLICATE_LISTING_WARNING: A similar active listing ('{duplicate.FoodName}') already exists for this location and pickup window. Acknowledge to create anyway.");
        }

        var donation = new Donation(
            Guid.NewGuid(),
            donor.DonorId,
            request.LocationId,
            request.FoodName,
            request.Category,
            request.DietType,
            request.Quantity,
            request.Unit,
            request.PreparedAt.ToUniversalTime(),
            safeUntil,
            request.PickupStart.ToUniversalTime(),
            request.PickupDeadline.ToUniversalTime(),
            request.Description,
            request.StorageNotes);

        await _donationRepository.AddAsync(donation, cancellationToken);
        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Created", null, new { donation.FoodName, donation.Quantity, donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donation, 0m);
    }

    public async Task<DonationDto> UpdateAsync(
        Guid userId,
        Guid donationId,
        UpdateDonationRequest request,
        CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);
        await EnsureLocationOwnedByDonorAsync(request.LocationId, donor.DonorId, cancellationToken);

        var utcNow = _dateTimeProvider.UtcNow;
        var safeUntil = await ComputeAndValidateSafetyWindowAsync(
            request.Category,
            request.PreparedAt,
            request.PickupStart,
            request.PickupDeadline,
            utcNow,
            cancellationToken);

        if (!request.AcknowledgeDuplicate)
        {
            var existing = await _donationRepository.GetByDonorIdAsync(donor.DonorId, 0, int.MaxValue, cancellationToken);
            var startUtc = request.PickupStart.ToUniversalTime();
            var deadlineUtc = request.PickupDeadline.ToUniversalTime();
            var duplicate = existing.FirstOrDefault(d =>
                d.Status is DonationStatus.Draft or DonationStatus.Available or DonationStatus.PartiallyReserved or DonationStatus.FullyReserved or DonationStatus.Paused
                && d.LocationId == request.LocationId
                && string.Equals(d.FoodName, request.FoodName.Trim(), StringComparison.OrdinalIgnoreCase)
                && d.PickupStart < deadlineUtc
                && d.PickupDeadline > startUtc);

            if (duplicate is not null)
                throw new ConflictException($"DUPLICATE_LISTING_WARNING: A similar active listing ('{duplicate.FoodName}') already exists for this location and pickup window. Acknowledge to create anyway.");
        }

        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);
        var existingRequests = await _requestRepository.GetByDonationIdAsync(donationId, 0, int.MaxValue, cancellationToken);
        var newDeadlineUtc = request.PickupDeadline.ToUniversalTime();
        if (newDeadlineUtc < donation.PickupDeadline)
        {
            var conflicting = existingRequests.FirstOrDefault(r =>
                r.IsActiveReservation
                && r.ExpectedArrivalAt.HasValue
                && r.ExpectedArrivalAt.Value > newDeadlineUtc);

            if (conflicting is not null)
                throw new ConflictException($"New pickup deadline ({newDeadlineUtc:u}) is earlier than a recipient's confirmed expected arrival ({conflicting.ExpectedArrivalAt!.Value:u}).");
        }

        var before = new { donation.FoodName, donation.Quantity, donation.PickupDeadline, donation.Status };

        try
        {
            donation.UpdateDetails(
                request.LocationId,
                request.FoodName,
                request.Category,
                request.DietType,
                request.Description,
                request.Quantity,
                request.Unit,
                request.PreparedAt.ToUniversalTime(),
                safeUntil,
                request.PickupStart.ToUniversalTime(),
                newDeadlineUtc,
                request.StorageNotes,
                reserved);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Updated", before, new { donation.FoodName, donation.Quantity, donation.PickupDeadline, donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (before.Quantity != donation.Quantity || before.PickupDeadline != donation.PickupDeadline)
        {
            foreach (var req in existingRequests.Where(r => r.IsActiveReservation || r.Status == DonationRequestStatus.Pending))
            {
                await _notificationService.SendAsync(new NotificationMessage(
                    req.RecipientOrganization.UserId,
                    NotificationType.DonationUpdated,
                    $"Listing '{donation.FoodName}' was updated (Quantity: {donation.Quantity} {donation.Unit}, Pickup deadline: {donation.PickupDeadline:g})."),
                    cancellationToken);
            }
        }

        return MapToDto(donation, reserved);
    }

    public async Task<DonationDto> GetByIdAsync(Guid donationId, CancellationToken cancellationToken = default)
    {
        var donation = await _donationRepository.GetByIdAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);
        return MapToDto(donation, reserved);
    }

    public async Task<PagedResult<DonationDto>> GetMineAsync(
        Guid userId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var skip = (page - 1) * size;

        var donations = await _donationRepository.GetByDonorIdAsync(donor.DonorId, skip, size, cancellationToken);
        var total = await _donationRepository.CountByDonorIdAsync(donor.DonorId, cancellationToken);

        var items = new List<DonationDto>(donations.Count);
        foreach (var donation in donations)
        {
            var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, cancellationToken);
            items.Add(MapToDto(donation, reserved));
        }

        return new PagedResult<DonationDto>(items, total, page, size);
    }

    public async Task<DonationDto> PublishAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);

        var before = new { donation.Status };
        try
        {
            donation.Publish(_dateTimeProvider.UtcNow);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Published", before, new { donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donation, 0m);
    }

    public async Task<DonationDto> PauseAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);
        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);

        var before = new { donation.Status };
        try
        {
            donation.Pause();
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Paused", before, new { donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donation, reserved);
    }

    public async Task<DonationDto> ResumeAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);
        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);

        var before = new { donation.Status };
        try
        {
            donation.Resume(_dateTimeProvider.UtcNow, reserved);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Resumed", before, new { donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donation, reserved);
    }

    public async Task<DonationDto> CloseAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);
        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);

        var before = new { donation.Status };
        try
        {
            donation.Close();
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, ex);
        }

        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Closed", before, new { donation.Status }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(donation, reserved);
    }

    public async Task<DonationDto> CancelAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);

        var activeRequests = await _requestRepository.GetActiveByDonationIdAsync(donationId, cancellationToken);
        var recipientUserIdsToNotify = new List<Guid>();

        var before = new { donation.Status };
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            try
            {
                donation.Cancel();
            }
            catch (InvalidOperationException ex)
            {
                throw new ConflictException(ex.Message, ex);
            }

            foreach (var req in activeRequests)
            {
                req.Cancel();
                if (req.RecipientOrganization is not null)
                    recipientUserIdsToNotify.Add(req.RecipientOrganization.UserId);
            }

            await _auditService.LogAsync(userId, "Donation", donation.DonationId, "Cancelled", before, new { donation.Status, CancelledRequestCount = activeRequests.Count }, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        foreach (var recipientUserId in recipientUserIdsToNotify.Distinct())
        {
            await _notificationService.SendAsync(new NotificationMessage(
                recipientUserId,
                NotificationType.DonationCancelled,
                $"Donation '{donation.FoodName}' has been cancelled by the donor."),
                cancellationToken);
        }

        return MapToDto(donation, 0m);
    }

    public async Task DeleteDraftAsync(Guid userId, Guid donationId, CancellationToken cancellationToken = default)
    {
        var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
        var donation = await GetOwnedDonationAsync(donationId, donor.DonorId, cancellationToken);

        if (donation.Status != DonationStatus.Draft)
            throw new ConflictException("Published or non-draft donations cannot be deleted.");

        _donationRepository.Remove(donation);
        await _auditService.LogAsync(userId, "Donation", donation.DonationId, "DraftDeleted", new { donation.FoodName, donation.Status }, null, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<NearbyDonationDto>> GetNearbyDonationsAsync(
        NearbyDonationsQuery query,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        if (query.RadiusKm <= 0)
            throw new ValidationException("Radius must be greater than zero.");

        var utcNow = _dateTimeProvider.UtcNow;
        var candidates = await _donationRepository.GetDiscoverableAsync(
            query.Category,
            query.DietType,
            query.MinQuantity,
            utcNow,
            cancellationToken);

        var matches = new List<NearbyDonationDto>();
        foreach (var donation in candidates)
        {
            if (donation.Location is null || donation.Donor is null)
                continue;

            var distanceKm = _geospatialService.CalculateDistanceKm(
                query.Latitude,
                query.Longitude,
                donation.Location.Latitude,
                donation.Location.Longitude);

            if (distanceKm > query.RadiusKm)
                continue;

            var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, cancellationToken);
            var remaining = donation.Quantity - reserved;
            if (remaining <= 0)
                continue;
            if (query.MinQuantity.HasValue && remaining < query.MinQuantity.Value)
                continue;
            if (query.MaxDeadline.HasValue && donation.PickupDeadline > query.MaxDeadline.Value.ToUniversalTime())
                continue;

            matches.Add(new NearbyDonationDto(
                donation.DonationId,
                donation.Donor.BusinessName,
                donation.FoodName,
                donation.Category,
                donation.DietType,
                donation.Description,
                remaining,
                donation.Unit,
                donation.PickupStart,
                donation.PickupDeadline,
                donation.SafeUntil,
                donation.Location.Address,
                donation.Location.Latitude,
                donation.Location.Longitude,
                Math.Round(distanceKm, 2)));
        }

        var ordered = (query.SortBy?.ToLowerInvariant()) switch
        {
            "deadline" => matches.OrderBy(m => m.PickupDeadline).ThenBy(m => m.DistanceKm).ToList(),
            "quantity" => matches.OrderByDescending(m => m.RemainingQuantity).ThenBy(m => m.DistanceKm).ToList(),
            _ => matches.OrderBy(m => m.DistanceKm).ToList()
        };
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var paged = ordered.Skip((page - 1) * size).Take(size).ToList();

        return new PagedResult<NearbyDonationDto>(paged, ordered.Count, page, size);
    }

    public async Task<PagedResult<NearbyDonorDto>> GetNearbyDonorsAsync(
        decimal latitude,
        decimal longitude,
        double radiusKm,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        if (radiusKm <= 0)
            throw new ValidationException("Radius must be greater than zero.");

        var utcNow = _dateTimeProvider.UtcNow;
        var verifiedDonors = await _donorRepository.GetVerifiedActiveAsync(cancellationToken);
        var discoverableDonations = await _donationRepository.GetDiscoverableAsync(
            null,
            null,
            null,
            utcNow,
            cancellationToken);

        var donationsByDonor = new Dictionary<Guid, List<NearbyDonationDto>>();
        foreach (var donation in discoverableDonations)
        {
            if (donation.Location is null || donation.Donor is null)
                continue;

            var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, cancellationToken);
            var remaining = donation.Quantity - reserved;
            if (remaining <= 0)
                continue;

            var donationDistance = _geospatialService.CalculateDistanceKm(
                latitude,
                longitude,
                donation.Location.Latitude,
                donation.Location.Longitude);

            var dto = new NearbyDonationDto(
                donation.DonationId,
                donation.Donor.BusinessName,
                donation.FoodName,
                donation.Category,
                donation.DietType,
                donation.Description,
                remaining,
                donation.Unit,
                donation.PickupStart,
                donation.PickupDeadline,
                donation.SafeUntil,
                donation.Location.Address,
                donation.Location.Latitude,
                donation.Location.Longitude,
                Math.Round(donationDistance, 2));

            if (!donationsByDonor.TryGetValue(donation.DonorId, out var list))
            {
                list = [];
                donationsByDonor[donation.DonorId] = list;
            }

            list.Add(dto);
        }

        var matches = new List<NearbyDonorDto>();
        foreach (var donor in verifiedDonors)
        {
            var locations = await _locationRepository.GetByOwnerAsync(
                LocationOwnerType.Donor,
                donor.DonorId,
                cancellationToken);

            var primaryLocation = locations.FirstOrDefault();
            if (primaryLocation is null)
                continue;

            var distanceKm = _geospatialService.CalculateDistanceKm(
                latitude,
                longitude,
                primaryLocation.Latitude,
                primaryLocation.Longitude);

            if (distanceKm > radiusKm)
                continue;

            donationsByDonor.TryGetValue(donor.DonorId, out var activeDonations);
            activeDonations ??= [];

            matches.Add(new NearbyDonorDto(
                donor.DonorId,
                donor.BusinessName,
                primaryLocation.Address,
                primaryLocation.Latitude,
                primaryLocation.Longitude,
                Math.Round(distanceKm, 2),
                activeDonations.Count,
                activeDonations));
        }

        var ordered = matches.OrderBy(m => m.DistanceKm).ToList();
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var paged = ordered.Skip((page - 1) * size).Take(size).ToList();

        return new PagedResult<NearbyDonorDto>(paged, ordered.Count, page, size);
    }

    public async Task<PagedResult<NearbyRecipientDto>> GetNearbyRecipientsAsync(
        Guid userId,
        Guid? donationId,
        decimal? latitude,
        decimal? longitude,
        double? radiusKm,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        decimal centerLat;
        decimal centerLng;
        double? maxRadiusKm = radiusKm;

        if (donationId.HasValue)
        {
            var donor = await GetVerifiedActiveDonorAsync(userId, cancellationToken);
            var donation = await _donationRepository.GetByIdWithDetailsAsync(donationId.Value, cancellationToken)
                ?? throw new NotFoundException("Donation", donationId.Value);

            if (donation.DonorId != donor.DonorId)
                throw new ForbiddenException("You do not own this donation.");

            centerLat = donation.Location.Latitude;
            centerLng = donation.Location.Longitude;
        }
        else if (latitude.HasValue && longitude.HasValue)
        {
            centerLat = latitude.Value;
            centerLng = longitude.Value;
        }
        else
        {
            throw new ValidationException("Either donationId or latitude and longitude must be provided.");
        }

        var verifiedRecipients = await _recipientRepository.GetVerifiedActiveAsync(cancellationToken);
        var matches = new List<NearbyRecipientDto>();

        foreach (var recipient in verifiedRecipients)
        {
            var locations = await _locationRepository.GetByOwnerAsync(
                LocationOwnerType.RecipientOrganization,
                recipient.RecipientId,
                cancellationToken);

            var primaryLocation = locations.FirstOrDefault();
            if (primaryLocation is null)
                continue;

            var distanceKm = _geospatialService.CalculateDistanceKm(
                centerLat,
                centerLng,
                primaryLocation.Latitude,
                primaryLocation.Longitude);

            var effectiveRadius = maxRadiusKm ?? (double)recipient.ServiceRadiusKm;
            if (distanceKm <= effectiveRadius)
            {
                var requestCount = await _requestRepository.CountByRecipientIdAsync(recipient.RecipientId, cancellationToken);
                matches.Add(new NearbyRecipientDto(
                    recipient.RecipientId,
                    recipient.OrganizationName,
                    recipient.Capacity,
                    recipient.ServiceRadiusKm,
                    recipient.CollectionCapability,
                    primaryLocation.Address,
                    primaryLocation.Latitude,
                    primaryLocation.Longitude,
                    Math.Round(distanceKm, 2),
                    requestCount));
            }
        }

        var ordered = matches.OrderBy(m => m.DistanceKm).ToList();
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        var paged = ordered.Skip((page - 1) * size).Take(size).ToList();

        return new PagedResult<NearbyRecipientDto>(paged, ordered.Count, page, size);
    }

    private async Task<Donor> GetVerifiedActiveDonorAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (user.Role != UserRole.Donor)
            throw new ForbiddenException("Only Donor accounts can perform this action.");
        if (user.AccountStatus != AccountStatus.Active)
            throw new ForbiddenException("Your account must be Active before managing donations.");

        var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Donor", userId);

        if (donor.VerificationStatus != VerificationStatus.Approved)
            throw new ForbiddenException("Your donor profile must be verified by an administrator.");

        return donor;
    }

    private async Task EnsureLocationOwnedByDonorAsync(Guid locationId, Guid donorId, CancellationToken cancellationToken)
    {
        var location = await _locationRepository.GetByIdAsync(locationId, cancellationToken)
            ?? throw new NotFoundException("Location", locationId);

        if (location.OwnerType != LocationOwnerType.Donor || location.OwnerId != donorId)
            throw new ForbiddenException("Selected pickup location does not belong to your donor profile.");
    }

    private async Task<Donation> GetOwnedDonationAsync(Guid donationId, Guid donorId, CancellationToken cancellationToken)
    {
        var donation = await _donationRepository.GetByIdAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        if (donation.DonorId != donorId)
            throw new ForbiddenException("You do not have permission to modify this donation.");

        return donation;
    }

    private async Task<DateTimeOffset> ComputeAndValidateSafetyWindowAsync(
        string category,
        DateTimeOffset preparedAt,
        DateTimeOffset pickupStart,
        DateTimeOffset pickupDeadline,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var preparedUtc = preparedAt.ToUniversalTime();
        if (preparedUtc > utcNow.Add(ClockSkewTolerance))
            throw new ValidationException("Preparation timestamp cannot be in the future.");

        var policy = await _policyRepository.GetActivePolicyForCategoryAsync(category.Trim(), utcNow, cancellationToken)
            ?? throw new ValidationException($"No active food-safety policy is configured for category '{category}'.");

        var safeUntil = preparedUtc.AddHours(policy.MaxHoldingHours);
        var startUtc = pickupStart.ToUniversalTime();
        var deadlineUtc = pickupDeadline.ToUniversalTime();

        if (deadlineUtc <= startUtc)
            throw new ValidationException("Pickup deadline must be later than pickup start.");
        if (deadlineUtc > safeUntil)
            throw new ValidationException($"Pickup deadline ({deadlineUtc:O}) cannot exceed the configured maximum safe holding window ({safeUntil:O}).");

        return safeUntil;
    }

    private static DonationDto MapToDto(Donation donation, decimal reservedQuantity) =>
        new(
            donation.DonationId,
            donation.DonorId,
            donation.LocationId,
            donation.FoodName,
            donation.Category,
            donation.DietType,
            donation.Description,
            donation.Quantity,
            reservedQuantity,
            Math.Max(0m, donation.Quantity - reservedQuantity),
            donation.Unit,
            donation.PreparedAt,
            donation.SafeUntil,
            donation.PickupStart,
            donation.PickupDeadline,
            donation.StorageNotes,
            donation.Status);
}
