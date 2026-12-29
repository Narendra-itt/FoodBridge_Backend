using FoodBridge.Domain.Entities;

namespace FoodBridge.Application.Features.Matching;

public sealed record MatchingScoreResult(
    int TotalScore,
    bool QuantityCompatible,
    bool AvailabilityCompatible,
    IReadOnlyList<string> Explanations,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Pure, explainable rule-based scoring engine independent of database and controller concerns.
/// </summary>
public sealed class RuleBasedMatchingEngine
{
    public MatchingScoreResult Score(
        Donation donation,
        decimal remainingQuantity,
        RecipientOrganization recipient,
        double distanceKm,
        MatchingConfiguration weights,
        DateTimeOffset utcNow)
    {
        var explanations = new List<string>();
        var warnings = new List<string>();

        var distanceScore = ScoreDistance(distanceKm, (double)recipient.ServiceRadiusKm, weights.DistanceWeight, explanations, warnings);
        var availabilityScore = ScoreAvailability(recipient.CollectionCapability, weights.CollectionAvailabilityWeight, explanations);
        var (quantityScore, quantityCompatible) = ScoreQuantity(remainingQuantity, recipient.Capacity, weights.QuantityWeight, explanations, warnings);
        var preferenceScore = ScoreFoodPreference(donation.Category, donation.DietType, weights.FoodPreferenceWeight, explanations);
        var (deadlineScore, availabilityCompatible) = ScoreDeadline(donation.EffectiveExpiry, utcNow, weights.PickupDeadlineWeight, explanations, warnings);
        var reliabilityScore = ScoreReliability(recipient.ReliabilityScore, weights.ReliabilityWeight, explanations);

        var total = Math.Clamp(
            distanceScore + availabilityScore + quantityScore + preferenceScore + deadlineScore + reliabilityScore,
            0,
            100);

        return new MatchingScoreResult(
            total,
            quantityCompatible,
            availabilityCompatible,
            explanations,
            warnings);
    }

    private static int ScoreDistance(
        double distanceKm,
        double serviceRadiusKm,
        int maxWeight,
        List<string> explanations,
        List<string> warnings)
    {
        if (serviceRadiusKm <= 0 || distanceKm > serviceRadiusKm)
        {
            warnings.Add($"Location is {distanceKm:F1} km away, outside recipient service radius ({serviceRadiusKm:F1} km).");
            return 0;
        }

        var ratio = 1.0 - (distanceKm / serviceRadiusKm);
        var score = (int)Math.Round(maxWeight * Math.Max(0.2, ratio));
        explanations.Add($"Distance suitability ({score}/{maxWeight}): {distanceKm:F1} km within {serviceRadiusKm:F1} km service radius.");
        return score;
    }

    private static int ScoreAvailability(
        string collectionCapability,
        int maxWeight,
        List<string> explanations)
    {
        var factor = collectionCapability.Equals("RefrigeratedVan", StringComparison.OrdinalIgnoreCase) ? 1.0
            : collectionCapability.Equals("InsulatedVehicle", StringComparison.OrdinalIgnoreCase) ? 0.9
            : 0.75;

        var score = (int)Math.Round(maxWeight * factor);
        explanations.Add($"Collection capability ({score}/{maxWeight}): {collectionCapability}.");
        return score;
    }

    private static (int Score, bool Compatible) ScoreQuantity(
        decimal remainingQuantity,
        int recipientCapacity,
        int maxWeight,
        List<string> explanations,
        List<string> warnings)
    {
        if (remainingQuantity <= 0 || recipientCapacity <= 0)
        {
            warnings.Add("No remaining quantity or recipient capacity available.");
            return (0, false);
        }

        if (recipientCapacity >= remainingQuantity)
        {
            explanations.Add($"Quantity suitability ({maxWeight}/{maxWeight}): Capacity ({recipientCapacity}) can absorb full remaining quantity ({remainingQuantity}).");
            return (maxWeight, true);
        }

        var ratio = (double)recipientCapacity / (double)remainingQuantity;
        var score = (int)Math.Round(maxWeight * Math.Clamp(ratio, 0.25, 0.9));
        warnings.Add($"Recipient capacity ({recipientCapacity}) is less than remaining quantity ({remainingQuantity}); partial allocation needed.");
        explanations.Add($"Quantity suitability ({score}/{maxWeight}): Partial capacity fit ({recipientCapacity}/{remainingQuantity}).");
        return (score, true);
    }

    private static int ScoreFoodPreference(
        string category,
        string dietType,
        int maxWeight,
        List<string> explanations)
    {
        explanations.Add($"Food compatibility ({maxWeight}/{maxWeight}): {category} ({dietType}) eligible for verified community distribution.");
        return maxWeight;
    }

    private static (int Score, bool Compatible) ScoreDeadline(
        DateTimeOffset effectiveExpiry,
        DateTimeOffset utcNow,
        int maxWeight,
        List<string> explanations,
        List<string> warnings)
    {
        var minutesRemaining = (effectiveExpiry - utcNow).TotalMinutes;
        if (minutesRemaining <= 0)
        {
            warnings.Add("Donation has already reached its pickup or food-safety deadline.");
            return (0, false);
        }

        if (minutesRemaining < 45)
        {
            var urgentScore = (int)Math.Round(maxWeight * 0.5);
            warnings.Add($"Urgent pickup window: only {Math.Round(minutesRemaining)} minutes remaining before expiry.");
            explanations.Add($"Pickup deadline ({urgentScore}/{maxWeight}): {Math.Round(minutesRemaining)} minutes remaining.");
            return (urgentScore, true);
        }

        explanations.Add($"Pickup deadline ({maxWeight}/{maxWeight}): {Math.Round(minutesRemaining)} minutes remaining.");
        return (maxWeight, true);
    }

    private static int ScoreReliability(
        decimal? reliabilityScore,
        int maxWeight,
        List<string> explanations)
    {
        if (!reliabilityScore.HasValue)
        {
            var neutral = (int)Math.Round(maxWeight * 0.8);
            explanations.Add($"Historical reliability ({neutral}/{maxWeight}): New/baseline verified organization.");
            return neutral;
        }

        var normalized = Math.Clamp((double)reliabilityScore.Value / 100.0, 0.0, 1.0);
        var score = (int)Math.Round(maxWeight * normalized);
        explanations.Add($"Historical reliability ({score}/{maxWeight}): {reliabilityScore.Value:F0}% score.");
        return score;
    }
}
