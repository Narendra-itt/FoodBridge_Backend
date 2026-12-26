using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.UnitTests;

public sealed class DonationRequestDomainTests
{
    [Fact]
    public void Accept_SetsPartiallyAccepted_WhenApprovedIsLessThanRequested()
    {
        var created = DateTimeOffset.UtcNow;
        var request = new DonationRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            20m,
            created.AddHours(1),
            created);

        request.Accept(12m);

        Assert.Equal(DonationRequestStatus.PartiallyAccepted, request.Status);
        Assert.Equal(12m, request.ApprovedQuantity);
        Assert.True(request.IsActiveReservation);
    }

    [Fact]
    public void HandoverConfirmation_CompletesOnlyWhenBothQuantitiesMatch()
    {
        var now = DateTimeOffset.UtcNow;
        var request = new DonationRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            20m,
            now.AddHours(1),
            now);

        request.Accept(20m);
        request.RecordDonorConfirmation(18m, now.AddMinutes(30));
        Assert.Equal(DonationRequestStatus.AwaitingPickup, request.Status);

        request.RecordRecipientConfirmation(18m, now.AddMinutes(31));
        Assert.Equal(DonationRequestStatus.Completed, request.Status);
        Assert.Equal(18m, request.ActualQuantity);
    }

    [Fact]
    public void HandoverConfirmation_EntersDisputed_WhenQuantitiesDiffer()
    {
        var now = DateTimeOffset.UtcNow;
        var request = new DonationRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            20m,
            now.AddHours(1),
            now);

        request.Accept(20m);
        request.RecordDonorConfirmation(20m, now.AddMinutes(30));
        request.RecordRecipientConfirmation(18m, now.AddMinutes(31));

        Assert.Equal(DonationRequestStatus.Disputed, request.Status);
        Assert.Null(request.ActualQuantity);
    }
}
