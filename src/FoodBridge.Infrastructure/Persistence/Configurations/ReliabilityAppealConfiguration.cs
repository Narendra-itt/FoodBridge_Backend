using FoodBridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodBridge.Infrastructure.Persistence.Configurations;

public sealed class ReliabilityAppealConfiguration : IEntityTypeConfiguration<ReliabilityAppeal>
{
    public void Configure(EntityTypeBuilder<ReliabilityAppeal> builder)
    {
        builder.ToTable("ReliabilityAppeals");
        builder.HasKey(a => a.AppealId);

        builder.Property(a => a.RecipientId).IsRequired();
        builder.Property(a => a.RequestId);
        builder.Property(a => a.Reason).IsRequired().HasMaxLength(1000);
        builder.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.AdminNotes).HasMaxLength(1000);
        builder.Property(a => a.ReviewedByUserId);
        builder.Property(a => a.AdjustedScore).HasPrecision(5, 2);
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.ReviewedAt);

        builder.HasOne(a => a.RecipientOrganization)
            .WithMany()
            .HasForeignKey(a => a.RecipientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.RecipientId, a.Status })
            .HasDatabaseName("IX_ReliabilityAppeals_RecipientId_Status");
    }
}
