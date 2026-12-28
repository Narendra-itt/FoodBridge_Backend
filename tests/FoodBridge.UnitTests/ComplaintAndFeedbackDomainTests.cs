using FoodBridge.Domain.Entities;
using FoodBridge.Domain.Enums;

namespace FoodBridge.UnitTests;

public class ComplaintAndFeedbackDomainTests
{
    [Fact]
    public void Complaint_Resolve_SetsResolutionAndClosesComplaint()
    {
        var complaint = new Complaint(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "QuantityMismatch",
            "Received 15 instead of 20 meals.",
            DateTimeOffset.UtcNow);

        Assert.Equal(ComplaintStatus.Open, complaint.Status);

        var adminId = Guid.NewGuid();
        var resolvedAt = DateTimeOffset.UtcNow;
        complaint.Resolve(adminId, "Verified discrepancy with donor and adjusted record.", resolvedAt);

        Assert.Equal(ComplaintStatus.Resolved, complaint.Status);
        Assert.Equal(adminId, complaint.ResolvedByUserId);
        Assert.Equal(resolvedAt, complaint.ResolvedAt);
        Assert.Throws<InvalidOperationException>(() =>
            complaint.Resolve(adminId, "Second resolution", DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Feedback_WithInvalidRating_ThrowsArgumentOutOfRange(int invalidRating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Feedback(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                invalidRating,
                "Test comment",
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Feedback_WithValidRating_StoresTrimmedComment()
    {
        var feedback = new Feedback(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            5,
            "  Punctual pickup and great coordination.  ",
            DateTimeOffset.UtcNow);

        Assert.Equal(5, feedback.Rating);
        Assert.Equal("Punctual pickup and great coordination.", feedback.Comment);
    }

    [Fact]
    public void FoodSafetyPolicy_Update_ValidatesPositiveHoldingHours()
    {
        var policy = new FoodSafetyPolicy(Guid.NewGuid(), "PreparedMeals", 4, DateTimeOffset.UtcNow, true);
        policy.Update(6, false);

        Assert.Equal(6, policy.MaxHoldingHours);
        Assert.False(policy.IsActive);
        Assert.Throws<ArgumentOutOfRangeException>(() => policy.Update(0, true));
    }
}
