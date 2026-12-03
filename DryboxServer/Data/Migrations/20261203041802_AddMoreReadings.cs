using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DryboxServer.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BatteryVoltage",
                table: "Readings",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Humidity",
                table: "Readings",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BatteryVoltage",
                table: "Readings");

            migrationBuilder.DropColumn(
                name: "Humidity",
                table: "Readings");
        }
    }
}
