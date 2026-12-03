using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceDirectorService.Migrations
{
    /// <inheritdoc />
    public partial class AddOutboxDeadLetterAndRaceConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // xmin — системная колонка PostgreSQL, создавать её не нужно.
            // Она используется только как concurrency token в модели EF.

            migrationBuilder.AddColumn<DateTime>(
                name: "DeadLetteredAt",
                table: "OutboxMessages",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeadLetteredAt",
                table: "OutboxMessages");
        }
    }
}
