using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartDoor.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBatteryTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Humidity",
                table: "SensorReadings");

            migrationBuilder.DropColumn(
                name: "Temperature",
                table: "SensorReadings");

            migrationBuilder.DropColumn(
                name: "LastHumidity",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "LastTemperature",
                table: "Devices");

            migrationBuilder.CreateTable(
                name: "BatteryTests",
                columns: table => new
                {
                    BatteryTestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeviceId = table.Column<int>(type: "int", nullable: false),
                    DoorId = table.Column<int>(type: "int", nullable: false),
                    BatteryName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RatedCapacitymAh = table.Column<int>(type: "int", nullable: false),
                    MeasuredCapacitymAh = table.Column<int>(type: "int", nullable: true),
                    DischargedCapacitymAh = table.Column<double>(type: "float", nullable: true),
                    VoltageV = table.Column<double>(type: "float", nullable: true),
                    DischargeCurrentA = table.Column<double>(type: "float", nullable: true),
                    CutoffVoltageV = table.Column<double>(type: "float", nullable: true),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DataSource = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ErrorCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatteryTests", x => x.BatteryTestId);
                    table.ForeignKey(
                        name: "FK_BatteryTests_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "DeviceId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatteryTests_Doors_DoorId",
                        column: x => x.DoorId,
                        principalTable: "Doors",
                        principalColumn: "DoorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BatteryTests_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "BatteryReadings",
                columns: table => new
                {
                    BatteryReadingId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatteryTestId = table.Column<int>(type: "int", nullable: false),
                    DeviceId = table.Column<int>(type: "int", nullable: false),
                    VoltageV = table.Column<double>(type: "float", nullable: true),
                    DischargeCurrentA = table.Column<double>(type: "float", nullable: true),
                    AccumulatedCapacitymAh = table.Column<double>(type: "float", nullable: true),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatteryReadings", x => x.BatteryReadingId);
                    table.ForeignKey(
                        name: "FK_BatteryReadings_BatteryTests_BatteryTestId",
                        column: x => x.BatteryTestId,
                        principalTable: "BatteryTests",
                        principalColumn: "BatteryTestId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BatteryReadings_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "DeviceId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BatteryReadings_BatteryTestId_RecordedAtUtc",
                table: "BatteryReadings",
                columns: new[] { "BatteryTestId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BatteryReadings_DeviceId_RecordedAtUtc",
                table: "BatteryReadings",
                columns: new[] { "DeviceId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BatteryTests_CreatedByUserId",
                table: "BatteryTests",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BatteryTests_DeviceId_RecordedAtUtc",
                table: "BatteryTests",
                columns: new[] { "DeviceId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BatteryTests_DoorId",
                table: "BatteryTests",
                column: "DoorId");

            migrationBuilder.CreateIndex(
                name: "IX_BatteryTests_Status",
                table: "BatteryTests",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BatteryReadings");

            migrationBuilder.DropTable(
                name: "BatteryTests");

            migrationBuilder.AddColumn<double>(
                name: "Humidity",
                table: "SensorReadings",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Temperature",
                table: "SensorReadings",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LastHumidity",
                table: "Devices",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LastTemperature",
                table: "Devices",
                type: "float",
                nullable: true);
        }
    }
}
