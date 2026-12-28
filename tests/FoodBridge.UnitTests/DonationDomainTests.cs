using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.UnitTests;

public sealed class DonationDomainTests
{
    [Fact]
    public void Constructor_Throws_WhenPickupDeadlineExceedsSafeUntil()
    {
        var preparedAt = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var safeUntil = preparedAt.AddHours(4);
        var pickupStart = preparedAt.AddHours(1);
        var pickupDeadline = safeUntil.AddMinutes(30);

        Assert.Throws<ArgumentException>(() => new Donation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Cooked Rice",
            "PreparedMeals",
            "Vegetarian",
            25m,
            "meals",
            preparedAt,
            safeUntil,
            pickupStart,
            pickupDeadline));
    }

    [Fact]
    public void UpdateDetails_Throws_WhenQuantityReducedBelowReserved()
    {
        var preparedAt = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var safeUntil = preparedAt.AddHours(4);
        var donation = new Donation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Vegetable Biryani",
            "PreparedMeals",
            "Vegan",
            40m,
            "meals",
            preparedAt,
            safeUntil,
            preparedAt.AddHours(1),
            safeUntil);

        donation.Publish(preparedAt.AddMinutes(10));

        Assert.Throws<InvalidOperationException>(() => donation.UpdateDetails(
            donation.LocationId,
            "Vegetable Biryani",
            "PreparedMeals",
            "Vegan",
            null,
            20m,
            "meals",
            preparedAt,
            safeUntil,
            preparedAt.AddHours(1),
            safeUntil,
            null,
            reservedQuantity: 25m));
    }

    [Fact]
    public void Resume_Throws_WhenDonationIsExpired()
    {
        var preparedAt = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var safeUntil = preparedAt.AddHours(4);
        var donation = new Donation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Sandwiches",
            "PreparedMeals",
            "Vegetarian",
            15m,
            "packs",
            preparedAt,
            safeUntil,
            preparedAt.AddHours(1),
            safeUntil);

        donation.Publish(preparedAt.AddMinutes(5));
        donation.Pause();

        Assert.Throws<InvalidOperationException>(() => donation.Resume(safeUntil.AddMinutes(1), 0m));
    }
}
