using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FoodBridge.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase2CoreBackend : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CollectionCapability",
                table: "RecipientOrganizations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "RecipientOrganizations",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Donors",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Donations",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StorageNotes",
                table: "Donations",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecisionReason",
                table: "DonationRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DonorConfirmedAt",
                table: "DonationRequests",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DonorReportedQuantity",
                table: "DonationRequests",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecipientConfirmedAt",
                table: "DonationRequests",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RecipientReportedQuantity",
                table: "DonationRequests",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Pickups",
                columns: table => new
                {
                    PickupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PickupStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PickupAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    HandoverAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NoShowAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EvidenceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DiscrepancyNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pickups", x => x.PickupId);
                    table.ForeignKey(
                        name: "FK_Pickups_DonationRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "DonationRequests",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    RefreshTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.RefreshTokenId);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "FoodSafetyPolicies",
                columns: new[] { "PolicyId", "EffectiveFrom", "FoodCategory", "IsActive", "MaxHoldingHours" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111101"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "PreparedMeals", true, 4 },
                    { new Guid("11111111-1111-1111-1111-111111111102"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "BakedGoods", true, 24 },
                    { new Guid("11111111-1111-1111-1111-111111111103"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "FreshProduce", true, 24 },
                    { new Guid("11111111-1111-1111-1111-111111111104"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "PackagedDryGoods", true, 72 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_RequestId",
                table: "Pickups",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId_ExpiresAt",
                table: "RefreshTokens",
                columns: new[] { "UserId", "ExpiresAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pickups");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DeleteData(
                table: "FoodSafetyPolicies",
                keyColumn: "PolicyId",
                keyValue: new Guid("11111111-1111-1111-1111-111111111101"));

            migrationBuilder.DeleteData(
                table: "FoodSafetyPolicies",
                keyColumn: "PolicyId",
                keyValue: new Guid("11111111-1111-1111-1111-111111111102"));

            migrationBuilder.DeleteData(
                table: "FoodSafetyPolicies",
                keyColumn: "PolicyId",
                keyValue: new Guid("11111111-1111-1111-1111-111111111103"));

            migrationBuilder.DeleteData(
                table: "FoodSafetyPolicies",
                keyColumn: "PolicyId",
                keyValue: new Guid("11111111-1111-1111-1111-111111111104"));

            migrationBuilder.DropColumn(
                name: "CollectionCapability",
                table: "RecipientOrganizations");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "RecipientOrganizations");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Donors");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "StorageNotes",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "DecisionReason",
                table: "DonationRequests");

            migrationBuilder.DropColumn(
                name: "DonorConfirmedAt",
                table: "DonationRequests");

            migrationBuilder.DropColumn(
                name: "DonorReportedQuantity",
                table: "DonationRequests");

            migrationBuilder.DropColumn(
                name: "RecipientConfirmedAt",
                table: "DonationRequests");

            migrationBuilder.DropColumn(
                name: "RecipientReportedQuantity",
                table: "DonationRequests");
        }
    }
}
