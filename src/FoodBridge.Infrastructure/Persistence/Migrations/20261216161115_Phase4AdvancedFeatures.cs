using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodBridge.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4AdvancedFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DonationImages",
                columns: table => new
                {
                    ImageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DonationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonationImages", x => x.ImageId);
                    table.CheckConstraint("CK_DonationImages_SizeBytes_Positive", "[SizeBytes] > 0");
                    table.ForeignKey(
                        name: "FK_DonationImages_Donations_DonationId",
                        column: x => x.DonationId,
                        principalTable: "Donations",
                        principalColumn: "DonationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MatchingConfigurations",
                columns: table => new
                {
                    ConfigurationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DistanceWeight = table.Column<int>(type: "int", nullable: false),
                    CollectionAvailabilityWeight = table.Column<int>(type: "int", nullable: false),
                    QuantityWeight = table.Column<int>(type: "int", nullable: false),
                    FoodPreferenceWeight = table.Column<int>(type: "int", nullable: false),
                    PickupDeadlineWeight = table.Column<int>(type: "int", nullable: false),
                    ReliabilityWeight = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchingConfigurations", x => x.ConfigurationId);
                });

            migrationBuilder.CreateTable(
                name: "WaitlistEntries",
                columns: table => new
                {
                    WaitlistEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DonationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    QueuePosition = table.Column<int>(type: "int", nullable: false),
                    OfferExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaitlistEntries", x => x.WaitlistEntryId);
                    table.CheckConstraint("CK_WaitlistEntries_QueuePosition_Positive", "[QueuePosition] > 0");
                    table.CheckConstraint("CK_WaitlistEntries_RequestedQuantity_Positive", "[RequestedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_WaitlistEntries_Donations_DonationId",
                        column: x => x.DonationId,
                        principalTable: "Donations",
                        principalColumn: "DonationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WaitlistEntries_RecipientOrganizations_RecipientId",
                        column: x => x.RecipientId,
                        principalTable: "RecipientOrganizations",
                        principalColumn: "RecipientId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "MatchingConfigurations",
                columns: new[] { "ConfigurationId", "CollectionAvailabilityWeight", "DistanceWeight", "FoodPreferenceWeight", "IsActive", "PickupDeadlineWeight", "QuantityWeight", "ReliabilityWeight", "UpdatedAt" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222201"), 20, 25, 15, true, 10, 20, 10, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.CreateIndex(
                name: "IX_DonationImages_DonationId",
                table: "DonationImages",
                column: "DonationId");

            migrationBuilder.CreateIndex(
                name: "IX_WaitlistEntries_DonationId_RecipientId_Status",
                table: "WaitlistEntries",
                columns: new[] { "DonationId", "RecipientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WaitlistEntries_DonationId_Status_QueuePosition",
                table: "WaitlistEntries",
                columns: new[] { "DonationId", "Status", "QueuePosition" });

            migrationBuilder.CreateIndex(
                name: "IX_WaitlistEntries_RecipientId",
                table: "WaitlistEntries",
                column: "RecipientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DonationImages");

            migrationBuilder.DropTable(
                name: "MatchingConfigurations");

            migrationBuilder.DropTable(
                name: "WaitlistEntries");
        }
    }
}
