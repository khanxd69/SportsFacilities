using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFacilities.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddListingAccessInstructions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccessInstructions",
                table: "Listings",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccessInstructions",
                table: "Listings");
        }
    }
}
