using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class PickupConfiguration : IEntityTypeConfiguration<Pickup>
{
    public void Configure(EntityTypeBuilder<Pickup> builder)
    {
        builder.ToTable("Pickups");

        builder.HasKey(p => p.PickupId);

        builder.Property(p => p.RequestId)
            .IsRequired();

        builder.Property(p => p.PickupStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.EvidenceReference)
            .HasMaxLength(500);

        builder.Property(p => p.DiscrepancyNotes)
            .HasMaxLength(1000);

        builder.HasOne(p => p.DonationRequest)
            .WithMany(r => r.Pickups)
            .HasForeignKey(p => p.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.RequestId)
            .IsUnique()
            .HasDatabaseName("IX_Pickups_RequestId");
    }
}
