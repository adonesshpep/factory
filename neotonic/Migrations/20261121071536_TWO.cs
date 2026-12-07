using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class TWO : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "technical_work_order_number_seq");

            migrationBuilder.CreateTable(
                name: "technical_work_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR technical_work_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    job_nature = table.Column<int>(type: "int", nullable: false),
                    repair_nature = table.Column<int>(type: "int", nullable: false),
                    required_job = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    received_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    estimated_period_hours = table.Column<int>(type: "int", nullable: true),
                    MachineId = table.Column<int>(type: "int", nullable: true),
                    fix_type = table.Column<int>(type: "int", nullable: true),
                    TechnicianId = table.Column<int>(type: "int", nullable: true),
                    repair_notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    completed_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technical_work_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technical_work_orders_departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_work_orders_machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_work_orders_workers_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technical_work_order_spare_parts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TechnicalWorkOrderId = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    serial_number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technical_work_order_spare_parts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_technical_work_order_spare_parts_technical_work_orders_TechnicalWorkOrderId",
                        column: x => x.TechnicalWorkOrderId,
                        principalTable: "technical_work_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_technical_work_order_spare_parts_TechnicalWorkOrderId",
                table: "technical_work_order_spare_parts",
                column: "TechnicalWorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_technical_work_orders_DepartmentId",
                table: "technical_work_orders",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_technical_work_orders_MachineId",
                table: "technical_work_orders",
                column: "MachineId");

            migrationBuilder.CreateIndex(
                name: "ix_technical_work_orders_number",
                table: "technical_work_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technical_work_orders_TechnicianId",
                table: "technical_work_orders",
                column: "TechnicianId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "technical_work_order_spare_parts");

            migrationBuilder.DropTable(
                name: "technical_work_orders");

            migrationBuilder.DropSequence(
                name: "technical_work_order_number_seq");
        }
    }
}
