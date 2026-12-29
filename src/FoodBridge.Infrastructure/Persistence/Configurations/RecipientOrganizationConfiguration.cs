using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class RecipientOrganizationConfiguration : IEntityTypeConfiguration<RecipientOrganization>
{
    public void Configure(EntityTypeBuilder<RecipientOrganization> builder)
    {
        builder.ToTable("RecipientOrganizations", table =>
        {
            table.HasCheckConstraint("CK_RecipientOrganizations_Capacity_Positive", "[Capacity] > 0");
            table.HasCheckConstraint("CK_RecipientOrganizations_ServiceRadiusKm_Positive", "[ServiceRadiusKm] > 0");
            table.HasCheckConstraint(
                "CK_RecipientOrganizations_ReliabilityScore_Range",
                "[ReliabilityScore] IS NULL OR ([ReliabilityScore] >= 0 AND [ReliabilityScore] <= 100)");
        });

        builder.HasKey(r => r.RecipientId);

        builder.Property(r => r.UserId)
            .IsRequired();

        builder.Property(r => r.OrganizationName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.Capacity)
            .IsRequired();

        builder.Property(r => r.ServiceRadiusKm)
            .IsRequired()
            .HasPrecision(8, 2);

        builder.Property(r => r.CollectionCapability)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.VerificationStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.RejectionReason)
            .HasMaxLength(500);

        builder.Property(r => r.ReliabilityScore)
            .HasPrecision(5, 2);

        builder.Property(r => r.ScoreOffset)
            .HasPrecision(5, 2)
            .HasDefaultValue(0m);

        builder.HasOne(r => r.User)
            .WithOne(u => u.RecipientOrganization)
            .HasForeignKey<RecipientOrganization>(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.UserId)
            .IsUnique()
            .HasDatabaseName("IX_RecipientOrganizations_UserId");

        builder.HasIndex(r => r.VerificationStatus)
            .HasDatabaseName("IX_RecipientOrganizations_VerificationStatus");
    }
}
