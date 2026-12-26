using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class DonationConfiguration : IEntityTypeConfiguration<Donation>
{
    public void Configure(EntityTypeBuilder<Donation> builder)
    {
        builder.ToTable("Donations", table =>
        {
            table.HasCheckConstraint("CK_Donations_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint(
                "CK_Donations_PickupWindow_Valid",
                "[PickupDeadline] > [PickupStart] AND [PickupDeadline] <= [SafeUntil]");
        });

        builder.HasKey(d => d.DonationId);

        builder.Property(d => d.DonorId)
            .IsRequired();

        builder.Property(d => d.LocationId)
            .IsRequired();

        builder.Property(d => d.FoodName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.Category)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.DietType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(d => d.Description)
            .HasMaxLength(1000);

        builder.Property(d => d.StorageNotes)
            .HasMaxLength(1000);

        builder.Property(d => d.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(d => d.Unit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(d => d.PreparedAt)
            .IsRequired();

        builder.Property(d => d.SafeUntil)
            .IsRequired();

        builder.Property(d => d.PickupStart)
            .IsRequired();

        builder.Property(d => d.PickupDeadline)
            .IsRequired();

        builder.Property(d => d.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(d => d.RowVersion)
            .IsRowVersion()
            .IsRequired();

        builder.HasOne(d => d.Donor)
            .WithMany(dn => dn.Donations)
            .HasForeignKey(d => d.DonorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Location)
            .WithMany(l => l.Donations)
            .HasForeignKey(d => d.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => d.DonorId)
            .HasDatabaseName("IX_Donations_DonorId");

        builder.HasIndex(d => new { d.Status, d.PickupDeadline, d.SafeUntil })
            .HasDatabaseName("IX_Donations_Status_PickupDeadline_SafeUntil");
    }
}
