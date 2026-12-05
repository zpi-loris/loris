using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Loris.Migrations
{
    /// <inheritdoc />
    public partial class add_device_to_automation_tracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "automation_function",
                columns: table => new
                {
                    automations_automation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    functions_function_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_automation_function", x => new { x.automations_automation_id, x.functions_function_id });
                    table.ForeignKey(
                        name: "fk_automation_function_automations_automations_automation_id",
                        column: x => x.automations_automation_id,
                        principalTable: "automations",
                        principalColumn: "automation_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_automation_function_functions_functions_function_id",
                        column: x => x.functions_function_id,
                        principalTable: "functions",
                        principalColumn: "function_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "automation_sensor",
                columns: table => new
                {
                    automations_automation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sensors_sensor_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_automation_sensor", x => new { x.automations_automation_id, x.sensors_sensor_id });
                    table.ForeignKey(
                        name: "fk_automation_sensor_automations_automations_automation_id",
                        column: x => x.automations_automation_id,
                        principalTable: "automations",
                        principalColumn: "automation_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_automation_sensor_sensors_sensors_sensor_id",
                        column: x => x.sensors_sensor_id,
                        principalTable: "sensors",
                        principalColumn: "sensor_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_automation_function_functions_function_id",
                table: "automation_function",
                column: "functions_function_id");

            migrationBuilder.CreateIndex(
                name: "ix_automation_sensor_sensors_sensor_id",
                table: "automation_sensor",
                column: "sensors_sensor_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "automation_function");

            migrationBuilder.DropTable(
                name: "automation_sensor");
        }
    }
}
