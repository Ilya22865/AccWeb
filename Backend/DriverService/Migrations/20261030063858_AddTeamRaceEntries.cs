using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DriverService.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamRaceEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeamEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeamId = table.Column<int>(type: "integer", nullable: false),
                    RaceId = table.Column<int>(type: "integer", nullable: false),
                    Slot = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CarNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamEntries", x => x.Id);
                    table.CheckConstraint("CK_TeamEntries_Slot", "\"Slot\" BETWEEN 1 AND 2");
                    table.ForeignKey(
                        name: "FK_TeamEntries_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamEntryDrivers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeamEntryId = table.Column<int>(type: "integer", nullable: false),
                    RaceId = table.Column<int>(type: "integer", nullable: false),
                    DriverId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamEntryDrivers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamEntryDrivers_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamEntryDrivers_TeamEntries_TeamEntryId",
                        column: x => x.TeamEntryId,
                        principalTable: "TeamEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeamEntries_TeamId_RaceId_Slot",
                table: "TeamEntries",
                columns: new[] { "TeamId", "RaceId", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamEntryDrivers_DriverId",
                table: "TeamEntryDrivers",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamEntryDrivers_RaceId_DriverId",
                table: "TeamEntryDrivers",
                columns: new[] { "RaceId", "DriverId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamEntryDrivers_TeamEntryId",
                table: "TeamEntryDrivers",
                column: "TeamEntryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeamEntryDrivers");

            migrationBuilder.DropTable(
                name: "TeamEntries");
        }
    }
}
