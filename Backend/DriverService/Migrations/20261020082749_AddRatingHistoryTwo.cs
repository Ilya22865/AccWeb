using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DriverService.Migrations
{
    /// <inheritdoc />
    public partial class AddRatingHistoryTwo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RatingHistory_Drivers_DriverId",
                table: "RatingHistory");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RatingHistory",
                table: "RatingHistory");

            migrationBuilder.RenameTable(
                name: "RatingHistory",
                newName: "RatingHistories");

            migrationBuilder.RenameIndex(
                name: "IX_RatingHistory_DriverId",
                table: "RatingHistories",
                newName: "IX_RatingHistories_DriverId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RatingHistories",
                table: "RatingHistories",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_RatingHistories_Drivers_DriverId",
                table: "RatingHistories",
                column: "DriverId",
                principalTable: "Drivers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RatingHistories_Drivers_DriverId",
                table: "RatingHistories");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RatingHistories",
                table: "RatingHistories");

            migrationBuilder.RenameTable(
                name: "RatingHistories",
                newName: "RatingHistory");

            migrationBuilder.RenameIndex(
                name: "IX_RatingHistories_DriverId",
                table: "RatingHistory",
                newName: "IX_RatingHistory_DriverId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RatingHistory",
                table: "RatingHistory",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_RatingHistory_Drivers_DriverId",
                table: "RatingHistory",
                column: "DriverId",
                principalTable: "Drivers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
