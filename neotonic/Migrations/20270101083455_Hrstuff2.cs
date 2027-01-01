using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class Hrstuff2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attendance_sheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    year = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    prepared_by_id = table.Column<int>(type: "int", nullable: false),
                    approved_by_id = table.Column<int>(type: "int", nullable: true),
                    approval_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_sheets", x => x.Id);
                    table.CheckConstraint("ck_attendance_sheets_month", "[month] BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_attendance_sheets_year", "[year] BETWEEN 2000 AND 2100");
                    table.ForeignKey(
                        name: "FK_attendance_sheets_workers_approved_by_id",
                        column: x => x.approved_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attendance_sheets_workers_prepared_by_id",
                        column: x => x.prepared_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_evaluations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    worker_id = table.Column<int>(type: "int", nullable: false),
                    evaluator_id = table.Column<int>(type: "int", nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: false),
                    job_title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    evaluation_type = table.Column<int>(type: "int", nullable: false),
                    evaluation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    hire_date = table.Column<DateOnly>(type: "date", nullable: false),
                    warnings_count = table.Column<int>(type: "int", nullable: false),
                    rewards_count = table.Column<int>(type: "int", nullable: false),
                    employee_comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    needs_training = table.Column<bool>(type: "bit", nullable: false),
                    training_description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    recommend_job_transfer = table.Column<bool>(type: "bit", nullable: false),
                    recommend_department_transfer = table.Column<bool>(type: "bit", nullable: false),
                    recommend_termination = table.Column<bool>(type: "bit", nullable: false),
                    evaluator_opinion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    management_decision = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_evaluations", x => x.Id);
                    table.CheckConstraint("ck_employee_evaluations_rewards", "[rewards_count] >= 0");
                    table.CheckConstraint("ck_employee_evaluations_warnings", "[warnings_count] >= 0");
                    table.ForeignKey(
                        name: "FK_employee_evaluations_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_evaluations_workers_evaluator_id",
                        column: x => x.evaluator_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_evaluations_workers_worker_id",
                        column: x => x.worker_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_warnings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    worker_id = table.Column<int>(type: "int", nullable: false),
                    issued_by_id = table.Column<int>(type: "int", nullable: false),
                    warning_number = table.Column<int>(type: "int", nullable: false),
                    warning_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    decided_by_id = table.Column<int>(type: "int", nullable: true),
                    decision_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_warnings", x => x.Id);
                    table.CheckConstraint("ck_employee_warnings_number", "[warning_number] >= 1");
                    table.ForeignKey(
                        name: "FK_employee_warnings_workers_decided_by_id",
                        column: x => x.decided_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_warnings_workers_issued_by_id",
                        column: x => x.issued_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_warnings_workers_worker_id",
                        column: x => x.worker_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attendance_entries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    attendance_sheet_id = table.Column<int>(type: "int", nullable: false),
                    worker_id = table.Column<int>(type: "int", nullable: false),
                    entry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    check_in = table.Column<TimeOnly>(type: "time", nullable: true),
                    check_out = table.Column<TimeOnly>(type: "time", nullable: true),
                    note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_attendance_entries_attendance_sheets_attendance_sheet_id",
                        column: x => x.attendance_sheet_id,
                        principalTable: "attendance_sheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_attendance_entries_workers_worker_id",
                        column: x => x.worker_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_evaluation_scores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    employee_evaluation_id = table.Column<int>(type: "int", nullable: false),
                    criterion_number = table.Column<int>(type: "int", nullable: false),
                    score = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_evaluation_scores", x => x.Id);
                    table.CheckConstraint("ck_evaluation_scores_criterion", "[criterion_number] BETWEEN 1 AND 10");
                    table.CheckConstraint("ck_evaluation_scores_score", "[score] BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_employee_evaluation_scores_employee_evaluations_employee_evaluation_id",
                        column: x => x.employee_evaluation_id,
                        principalTable: "employee_evaluations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_entries_attendance_sheet_id_worker_id_entry_date",
                table: "attendance_entries",
                columns: new[] { "attendance_sheet_id", "worker_id", "entry_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_attendance_entries_worker_id_entry_date",
                table: "attendance_entries",
                columns: new[] { "worker_id", "entry_date" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_sheets_approved_by_id",
                table: "attendance_sheets",
                column: "approved_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_attendance_sheets_prepared_by_id",
                table: "attendance_sheets",
                column: "prepared_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_attendance_sheets_year_month",
                table: "attendance_sheets",
                columns: new[] { "year", "month" },
                unique: true,
                filter: "[is_active] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_employee_evaluation_scores_employee_evaluation_id_criterion_number",
                table: "employee_evaluation_scores",
                columns: new[] { "employee_evaluation_id", "criterion_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employee_evaluations_department_id",
                table: "employee_evaluations",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_evaluations_evaluation_date",
                table: "employee_evaluations",
                column: "evaluation_date");

            migrationBuilder.CreateIndex(
                name: "IX_employee_evaluations_evaluator_id",
                table: "employee_evaluations",
                column: "evaluator_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_evaluations_worker_id",
                table: "employee_evaluations",
                column: "worker_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_warnings_decided_by_id",
                table: "employee_warnings",
                column: "decided_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_warnings_issued_by_id",
                table: "employee_warnings",
                column: "issued_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_warnings_warning_date",
                table: "employee_warnings",
                column: "warning_date");

            migrationBuilder.CreateIndex(
                name: "IX_employee_warnings_worker_id_warning_number",
                table: "employee_warnings",
                columns: new[] { "worker_id", "warning_number" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attendance_entries");

            migrationBuilder.DropTable(
                name: "employee_evaluation_scores");

            migrationBuilder.DropTable(
                name: "employee_warnings");

            migrationBuilder.DropTable(
                name: "attendance_sheets");

            migrationBuilder.DropTable(
                name: "employee_evaluations");
        }
    }
}
