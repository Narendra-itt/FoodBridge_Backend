using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Locations", table =>
        {
            table.HasCheckConstraint("CK_Locations_Latitude_Range", "[Latitude] >= -90 AND [Latitude] <= 90");
            table.HasCheckConstraint("CK_Locations_Longitude_Range", "[Longitude] >= -180 AND [Longitude] <= 180");
        });

        builder.HasKey(l => l.LocationId);

        builder.Property(l => l.OwnerType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(l => l.OwnerId)
            .IsRequired();

        builder.Property(l => l.Address)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(l => l.Latitude)
            .IsRequired()
            .HasPrecision(9, 6);

        builder.Property(l => l.Longitude)
            .IsRequired()
            .HasPrecision(9, 6);

        builder.HasIndex(l => new { l.OwnerType, l.OwnerId })
            .HasDatabaseName("IX_Locations_OwnerType_OwnerId");
    }
}
