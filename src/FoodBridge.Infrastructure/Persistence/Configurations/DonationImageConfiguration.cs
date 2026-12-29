using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class DonationImageConfiguration : IEntityTypeConfiguration<DonationImage>
{
    public void Configure(EntityTypeBuilder<DonationImage> builder)
    {
        builder.ToTable("DonationImages", table =>
        {
            table.HasCheckConstraint("CK_DonationImages_SizeBytes_Positive", "[SizeBytes] > 0");
        });

        builder.HasKey(i => i.ImageId);

        builder.Property(i => i.DonationId).IsRequired();
        builder.Property(i => i.FileName).IsRequired().HasMaxLength(255);
        builder.Property(i => i.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(i => i.SizeBytes).IsRequired();
        builder.Property(i => i.StoragePath).IsRequired().HasMaxLength(500);
        builder.Property(i => i.UploadedAt).IsRequired();

        builder.HasOne(i => i.Donation)
            .WithMany()
            .HasForeignKey(i => i.DonationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(i => i.DonationId)
            .HasDatabaseName("IX_DonationImages_DonationId");
    }
}
