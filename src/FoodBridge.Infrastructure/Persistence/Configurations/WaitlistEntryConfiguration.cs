using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries", table =>
        {
            table.HasCheckConstraint("CK_WaitlistEntries_RequestedQuantity_Positive", "[RequestedQuantity] > 0");
            table.HasCheckConstraint("CK_WaitlistEntries_QueuePosition_Positive", "[QueuePosition] > 0");
        });

        builder.HasKey(w => w.WaitlistEntryId);

        builder.Property(w => w.DonationId).IsRequired();
        builder.Property(w => w.RecipientId).IsRequired();
        builder.Property(w => w.RequestedQuantity).IsRequired().HasPrecision(18, 3);
        builder.Property(w => w.QueuePosition).IsRequired();
        builder.Property(w => w.Status).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(w => w.CreatedAt).IsRequired();

        builder.HasOne(w => w.Donation)
            .WithMany()
            .HasForeignKey(w => w.DonationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(w => w.RecipientOrganization)
            .WithMany()
            .HasForeignKey(w => w.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(w => new { w.DonationId, w.Status, w.QueuePosition })
            .HasDatabaseName("IX_WaitlistEntries_DonationId_Status_QueuePosition");

        builder.HasIndex(w => new { w.DonationId, w.RecipientId, w.Status })
            .HasDatabaseName("IX_WaitlistEntries_DonationId_RecipientId_Status");
    }
}
