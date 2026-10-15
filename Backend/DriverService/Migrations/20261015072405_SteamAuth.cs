using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DriverService.Migrations
{
    /// <inheritdoc />
    public partial class SteamAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FullName",
                table: "Drivers",
                newName: "NickName");

            migrationBuilder.AddColumn<string>(
                name: "SteamId",
                table: "Drivers",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_SteamId",
                table: "Drivers",
                column: "SteamId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Drivers_SteamId",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "SteamId",
                table: "Drivers");

            migrationBuilder.RenameColumn(
                name: "NickName",
                table: "Drivers",
                newName: "FullName");
        }
    }
}
