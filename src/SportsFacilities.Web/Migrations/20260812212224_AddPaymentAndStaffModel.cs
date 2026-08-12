using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SportsFacilities.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentAndStaffModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ChiefAdminId",
                table: "AdminAccounts",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ReferenceType = table.Column<int>(type: "integer", nullable: false),
                    ReferenceId = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    GatewayReference = table.Column<string>(type: "text", nullable: true),
                    RecordedByAdminId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payments_AdminAccounts_RecordedByAdminId",
                        column: x => x.RecordedByAdminId,
                        principalTable: "AdminAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Payments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffListingPermissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StaffAdminId = table.Column<int>(type: "integer", nullable: false),
                    ListingId = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffListingPermissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffListingPermissions_AdminAccounts_StaffAdminId",
                        column: x => x.StaffAdminId,
                        principalTable: "AdminAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StaffListingPermissions_Listings_ListingId",
                        column: x => x.ListingId,
                        principalTable: "Listings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdminAccounts_ChiefAdminId",
                table: "AdminAccounts",
                column: "ChiefAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_RecordedByAdminId",
                table: "Payments",
                column: "RecordedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_UserId",
                table: "Payments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffListingPermissions_ListingId",
                table: "StaffListingPermissions",
                column: "ListingId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffListingPermissions_StaffAdminId_ListingId",
                table: "StaffListingPermissions",
                columns: new[] { "StaffAdminId", "ListingId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AdminAccounts_AdminAccounts_ChiefAdminId",
                table: "AdminAccounts",
                column: "ChiefAdminId",
                principalTable: "AdminAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdminAccounts_AdminAccounts_ChiefAdminId",
                table: "AdminAccounts");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "StaffListingPermissions");

            migrationBuilder.DropIndex(
                name: "IX_AdminAccounts_ChiefAdminId",
                table: "AdminAccounts");

            migrationBuilder.DropColumn(
                name: "ChiefAdminId",
                table: "AdminAccounts");
        }
    }
}
