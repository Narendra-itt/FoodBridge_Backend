using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class DonationRequestConfiguration : IEntityTypeConfiguration<DonationRequest>
{
    public void Configure(EntityTypeBuilder<DonationRequest> builder)
    {
        builder.ToTable("DonationRequests", table =>
        {
            table.HasCheckConstraint("CK_DonationRequests_RequestedQuantity_Positive", "[RequestedQuantity] > 0");
            table.HasCheckConstraint(
                "CK_DonationRequests_ApprovedQuantity_NonNegative",
                "[ApprovedQuantity] IS NULL OR [ApprovedQuantity] >= 0");
            table.HasCheckConstraint(
                "CK_DonationRequests_ActualQuantity_NonNegative",
                "[ActualQuantity] IS NULL OR [ActualQuantity] >= 0");
        });

        builder.HasKey(r => r.RequestId);

        builder.Property(r => r.DonationId)
            .IsRequired();

        builder.Property(r => r.RecipientId)
            .IsRequired();

        builder.Property(r => r.RequestedQuantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(r => r.ApprovedQuantity)
            .HasPrecision(18, 3);

        builder.Property(r => r.ActualQuantity)
            .HasPrecision(18, 3);

        builder.Property(r => r.DonorReportedQuantity)
            .HasPrecision(18, 3);

        builder.Property(r => r.RecipientReportedQuantity)
            .HasPrecision(18, 3);

        builder.Property(r => r.DecisionReason)
            .HasMaxLength(500);

        builder.Property(r => r.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.CreatedAt)
            .IsRequired();

        builder.HasOne(r => r.Donation)
            .WithMany(d => d.DonationRequests)
            .HasForeignKey(r => r.DonationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.RecipientOrganization)
            .WithMany(o => o.DonationRequests)
            .HasForeignKey(r => r.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.DonationId, r.Status })
            .HasDatabaseName("IX_DonationRequests_DonationId_Status");

        builder.HasIndex(r => new { r.RecipientId, r.Status })
            .HasDatabaseName("IX_DonationRequests_RecipientId_Status");
    }
}
