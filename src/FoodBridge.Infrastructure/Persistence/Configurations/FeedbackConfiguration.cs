using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> builder)
    {
        builder.ToTable("Feedbacks", table =>
        {
            table.HasCheckConstraint("CK_Feedbacks_Rating_Range", "[Rating] >= 1 AND [Rating] <= 5");
        });

        builder.HasKey(f => f.FeedbackId);
        builder.Property(f => f.Rating).IsRequired();
        builder.Property(f => f.Comment).HasMaxLength(1000);
        builder.Property(f => f.CreatedAt).IsRequired();

        builder.HasOne(f => f.Request)
            .WithMany()
            .HasForeignKey(f => f.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.ReviewerUser)
            .WithMany()
            .HasForeignKey(f => f.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.RevieweeUser)
            .WithMany()
            .HasForeignKey(f => f.RevieweeUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(f => new { f.RequestId, f.ReviewerUserId })
            .IsUnique()
            .HasDatabaseName("UQ_Feedbacks_RequestId_ReviewerUserId");
    }
}
