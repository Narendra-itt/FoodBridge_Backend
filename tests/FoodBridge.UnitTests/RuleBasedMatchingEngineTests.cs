using FoodBridge.Application.Features.Matching;
using FoodBridge.Domain.Entities;

namespace FoodBridge.UnitTests;

public sealed class RuleBasedMatchingEngineTests
{
    [Fact]
    public void Score_ReturnsHighScoreAndExplanations_WhenRecipientIsCloseAndHasCapacity()
    {
        var now = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var donation = new Donation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Fresh Sandwiches",
            "PreparedMeals",
            "Vegetarian",
            20m,
            "packs",
            now,
            now.AddHours(4),
            now.AddMinutes(30),
            now.AddHours(3));

        var recipient = new RecipientOrganization(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "City Shelter",
            capacity: 50,
            serviceRadiusKm: 15m,
            collectionCapability: "RefrigeratedVan",
            reliabilityScore: 95m);

        var weights = new MatchingConfiguration(Guid.NewGuid(), 25, 20, 20, 15, 10, 10, now);
        var engine = new RuleBasedMatchingEngine();

        var result = engine.Score(donation, 20m, recipient, distanceKm: 2.0, weights, now.AddMinutes(15));

        Assert.True(result.TotalScore >= 85);
        Assert.True(result.QuantityCompatible);
        Assert.True(result.AvailabilityCompatible);
        Assert.NotEmpty(result.Explanations);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Score_AddsWarning_WhenRecipientCapacityIsPartial()
    {
        var now = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var donation = new Donation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Cooked Rice",
            "PreparedMeals",
            "Vegan",
            50m,
            "meals",
            now,
            now.AddHours(4),
            now.AddMinutes(15),
            now.AddHours(3));

        var recipient = new RecipientOrganization(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Small Kitchen",
            capacity: 20,
            serviceRadiusKm: 10m,
            collectionCapability: "SelfPickup");

        var weights = new MatchingConfiguration(Guid.NewGuid(), 25, 20, 20, 15, 10, 10, now);
        var engine = new RuleBasedMatchingEngine();

        var result = engine.Score(donation, 50m, recipient, distanceKm: 3.0, weights, now.AddMinutes(15));

        Assert.True(result.QuantityCompatible);
        Assert.Contains(result.Warnings, w => w.Contains("partial allocation"));
    }
}
