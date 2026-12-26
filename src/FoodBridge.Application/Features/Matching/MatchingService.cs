using FoodBridge.Application.Common;
using FoodBridge.Application.Exceptions;
using FoodBridge.Application.Interfaces;
using FoodBridge.Application.Interfaces.Repositories;
using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.Application.Features.Matching;

public sealed class MatchingService : IMatchingService
{
    private readonly IDonorRepository _donorRepository;
    private readonly IRecipientRepository _recipientRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IDonationRepository _donationRepository;
    private readonly IDonationRequestRepository _requestRepository;
    private readonly IMatchingConfigurationRepository _configRepository;
    private readonly IGeospatialService _geospatialService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly RuleBasedMatchingEngine _scoringEngine = new();

    public MatchingService(
        IDonorRepository donorRepository,
        IRecipientRepository recipientRepository,
        ILocationRepository locationRepository,
        IDonationRepository donationRepository,
        IDonationRequestRepository requestRepository,
        IMatchingConfigurationRepository configRepository,
        IGeospatialService geospatialService,
        IDateTimeProvider dateTimeProvider)
    {
        _donorRepository = donorRepository;
        _recipientRepository = recipientRepository;
        _locationRepository = locationRepository;
        _donationRepository = donationRepository;
        _requestRepository = requestRepository;
        _configRepository = configRepository;
        _geospatialService = geospatialService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<MatchedRecipientDto>> GetMatchedRecipientsForDonationAsync(
        Guid userId,
        UserRole role,
        Guid donationId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var donation = await _donationRepository.GetByIdWithDetailsAsync(donationId, cancellationToken)
            ?? throw new NotFoundException("Donation", donationId);

        if (role == UserRole.Donor)
        {
            var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("Donor", userId);
            if (donation.DonorId != donor.DonorId)
                throw new ForbiddenException("You do not own this donation.");
        }
        else if (role != UserRole.Admin)
        {
            throw new ForbiddenException("Only donors or administrators can view matched recipients for a donation.");
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donationId, cancellationToken);
        var remaining = Math.Max(0m, donation.Quantity - reserved);
        var weights = await GetEffectiveWeightsAsync(utcNow, cancellationToken);
        var recipients = await _recipientRepository.GetVerifiedActiveAsync(cancellationToken);

        var matches = new List<MatchedRecipientDto>();
        foreach (var recipient in recipients)
        {
            var locations = await _locationRepository.GetByOwnerAsync(
                LocationOwnerType.RecipientOrganization,
                recipient.RecipientId,
                cancellationToken);
            var primaryLocation = locations.FirstOrDefault();
            if (primaryLocation is null)
                continue;

            var distanceKm = _geospatialService.CalculateDistanceKm(
                donation.Location.Latitude,
                donation.Location.Longitude,
                primaryLocation.Latitude,
                primaryLocation.Longitude);

            if (distanceKm > (double)recipient.ServiceRadiusKm)
                continue;

            var score = _scoringEngine.Score(donation, remaining, recipient, distanceKm, weights, utcNow);
            matches.Add(new MatchedRecipientDto(
                recipient.RecipientId,
                recipient.OrganizationName,
                recipient.Capacity,
                recipient.ServiceRadiusKm,
                recipient.CollectionCapability,
                Math.Round(distanceKm, 2),
                score.TotalScore,
                score.QuantityCompatible,
                score.AvailabilityCompatible,
                score.Explanations,
                score.Warnings));
        }

        var ordered = matches.OrderByDescending(m => m.MatchScore).ThenBy(m => m.DistanceKm).ToList();
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        return new PagedResult<MatchedRecipientDto>(
            ordered.Skip((page - 1) * size).Take(size).ToList(),
            ordered.Count,
            page,
            size);
    }

    public async Task<PagedResult<MatchedDonationDto>> GetMatchedDonationsForRecipientAsync(
        Guid userId,
        UserRole role,
        Guid recipientId,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _recipientRepository.GetByIdAsync(recipientId, cancellationToken)
            ?? throw new NotFoundException("RecipientOrganization", recipientId);

        if (role == UserRole.RecipientOrganization && recipient.UserId != userId)
            throw new ForbiddenException("You can only view matched donations for your own organization.");
        if (role is not (UserRole.RecipientOrganization or UserRole.Admin))
            throw new ForbiddenException("Your role cannot access recipient donation matches.");

        if (recipient.VerificationStatus != VerificationStatus.Approved || recipient.User.AccountStatus != AccountStatus.Active)
            throw new ForbiddenException("Only active and verified recipient organizations receive matches.");

        var locations = await _locationRepository.GetByOwnerAsync(
            LocationOwnerType.RecipientOrganization,
            recipient.RecipientId,
            cancellationToken);
        var primaryLocation = locations.FirstOrDefault();
        if (primaryLocation is null)
            return new PagedResult<MatchedDonationDto>([], 0, paging.NormalizedPageNumber, paging.NormalizedPageSize);

        var utcNow = _dateTimeProvider.UtcNow;
        var weights = await GetEffectiveWeightsAsync(utcNow, cancellationToken);
        var candidates = await _donationRepository.GetDiscoverableAsync(null, null, null, utcNow, cancellationToken);

        var matches = new List<MatchedDonationDto>();
        foreach (var donation in candidates)
        {
            var reserved = await _requestRepository.GetActiveReservedQuantityAsync(donation.DonationId, cancellationToken);
            var remaining = donation.Quantity - reserved;
            if (remaining <= 0)
                continue;

            var distanceKm = _geospatialService.CalculateDistanceKm(
                primaryLocation.Latitude,
                primaryLocation.Longitude,
                donation.Location.Latitude,
                donation.Location.Longitude);

            if (distanceKm > (double)recipient.ServiceRadiusKm)
                continue;

            var score = _scoringEngine.Score(donation, remaining, recipient, distanceKm, weights, utcNow);
            matches.Add(new MatchedDonationDto(
                donation.DonationId,
                donation.Donor.BusinessName,
                donation.FoodName,
                donation.Category,
                donation.DietType,
                remaining,
                donation.Unit,
                donation.PickupDeadline,
                donation.SafeUntil,
                donation.Location.Address,
                Math.Round(distanceKm, 2),
                score.TotalScore,
                score.QuantityCompatible,
                score.AvailabilityCompatible,
                score.Explanations,
                score.Warnings));
        }

        var ordered = matches.OrderByDescending(m => m.MatchScore).ThenBy(m => m.DistanceKm).ToList();
        var page = paging.NormalizedPageNumber;
        var size = paging.NormalizedPageSize;
        return new PagedResult<MatchedDonationDto>(
            ordered.Skip((page - 1) * size).Take(size).ToList(),
            ordered.Count,
            page,
            size);
    }

    public async Task<PagedResult<MatchingRecommendationDto>> GetRecommendationsAsync(
        Guid userId,
        UserRole role,
        PagedRequest paging,
        CancellationToken cancellationToken = default)
    {
        if (role == UserRole.RecipientOrganization)
        {
            var recipient = await _recipientRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("RecipientOrganization", userId);

            var matched = await GetMatchedDonationsForRecipientAsync(userId, role, recipient.RecipientId, paging, cancellationToken);
            var items = matched.Items.Select(d => new MatchingRecommendationDto(
                "Donation",
                d.DonationId,
                $"{d.FoodName} ({d.RemainingQuantity} {d.Unit})",
                d.MatchScore,
                d.DistanceKm,
                d.QuantityCompatible,
                d.AvailabilityCompatible,
                d.Explanations,
                d.Warnings)).ToList();

            return new PagedResult<MatchingRecommendationDto>(items, matched.TotalCount, matched.PageNumber, matched.PageSize);
        }

        if (role == UserRole.Donor)
        {
            var donor = await _donorRepository.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("Donor", userId);
            var donations = await _donationRepository.GetByDonorIdAsync(donor.DonorId, 0, 5, cancellationToken);
            var activeDonation = donations.FirstOrDefault(d =>
                d.Status is DonationStatus.Available or DonationStatus.PartiallyReserved);

            if (activeDonation is null)
                return new PagedResult<MatchingRecommendationDto>([], 0, paging.NormalizedPageNumber, paging.NormalizedPageSize);

            var matched = await GetMatchedRecipientsForDonationAsync(userId, role, activeDonation.DonationId, paging, cancellationToken);
            var items = matched.Items.Select(r => new MatchingRecommendationDto(
                "RecipientOrganization",
                r.RecipientId,
                r.OrganizationName,
                r.MatchScore,
                r.DistanceKm,
                r.QuantityCompatible,
                r.AvailabilityCompatible,
                r.Explanations,
                r.Warnings)).ToList();

            return new PagedResult<MatchingRecommendationDto>(items, matched.TotalCount, matched.PageNumber, matched.PageSize);
        }

        return new PagedResult<MatchingRecommendationDto>([], 0, paging.NormalizedPageNumber, paging.NormalizedPageSize);
    }

    private async Task<MatchingConfiguration> GetEffectiveWeightsAsync(
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        return await _configRepository.GetActiveConfigurationAsync(cancellationToken)
            ?? new MatchingConfiguration(Guid.NewGuid(), 25, 20, 20, 15, 10, 10, utcNow);
    }
}
