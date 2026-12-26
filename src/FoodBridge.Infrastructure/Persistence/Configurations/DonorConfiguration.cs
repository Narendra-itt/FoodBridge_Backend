using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class DonorConfiguration : IEntityTypeConfiguration<Donor>
{
    public void Configure(EntityTypeBuilder<Donor> builder)
    {
        builder.ToTable("Donors");

        builder.HasKey(d => d.DonorId);

        builder.Property(d => d.UserId)
            .IsRequired();

        builder.Property(d => d.BusinessName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.VerificationStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(d => d.RejectionReason)
            .HasMaxLength(500);

        builder.HasOne(d => d.User)
            .WithOne(u => u.Donor)
            .HasForeignKey<Donor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => d.UserId)
            .IsUnique()
            .HasDatabaseName("IX_Donors_UserId");

        builder.HasIndex(d => d.VerificationStatus)
            .HasDatabaseName("IX_Donors_VerificationStatus");
    }
}
