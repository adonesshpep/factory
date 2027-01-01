using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class restofhr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "employee_file_checklists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    employee_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    review_date = table.Column<DateOnly>(type: "date", nullable: false),
                    completion_deadline = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_file_checklists", x => x.Id);
                    table.CheckConstraint("ck_file_checklists_deadline", "[completion_deadline] IS NULL OR [completion_deadline] >= [review_date]");
                });

            migrationBuilder.CreateTable(
                name: "job_applications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    position_applied = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    first_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    last_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    mother_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    birth_place = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    current_residence = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    phone_number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    completed_military_service = table.Column<bool>(type: "bit", nullable: true),
                    marital_status = table.Column<int>(type: "int", nullable: true),
                    family_members_count = table.Column<int>(type: "int", nullable: true),
                    smokes = table.Column<bool>(type: "bit", nullable: false),
                    has_diseases = table.Column<bool>(type: "bit", nullable: false),
                    diseases_description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    qualification = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    graduation_year = table.Column<int>(type: "int", nullable: true),
                    graduation_grade = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    postgraduate_studies = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    computer_proficiency = table.Column<int>(type: "int", nullable: true),
                    computer_programs = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    experience_and_skills = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    worked_before = table.Column<bool>(type: "bit", nullable: false),
                    previous_work_field = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    reason_for_leaving = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    why_this_company = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    knows_work_system = table.Column<bool>(type: "bit", nullable: false),
                    application_date = table.Column<DateOnly>(type: "date", nullable: false),
                    hr_notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    management_notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_applications", x => x.Id);
                    table.CheckConstraint("ck_job_applications_family_members", "[family_members_count] IS NULL OR [family_members_count] >= 0");
                    table.CheckConstraint("ck_job_applications_graduation_year", "[graduation_year] IS NULL OR [graduation_year] BETWEEN 1950 AND 2100");
                });

            migrationBuilder.CreateTable(
                name: "leave_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    worker_id = table.Column<int>(type: "int", nullable: false),
                    request_date = table.Column<DateOnly>(type: "date", nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: false),
                    work_place = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    job_title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    manager_id = table.Column<int>(type: "int", nullable: true),
                    manager_decision_date = table.Column<DateOnly>(type: "date", nullable: true),
                    hr_manager_id = table.Column<int>(type: "int", nullable: true),
                    hr_decision_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_requests", x => x.Id);
                    table.CheckConstraint("ck_leave_requests_dates", "[end_date] >= [start_date]");
                    table.ForeignKey(
                        name: "FK_leave_requests_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_leave_requests_workers_hr_manager_id",
                        column: x => x.hr_manager_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_leave_requests_workers_manager_id",
                        column: x => x.manager_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_leave_requests_workers_worker_id",
                        column: x => x.worker_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "manpower_plans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    year = table.Column<int>(type: "int", nullable: false),
                    prepared_by_id = table.Column<int>(type: "int", nullable: false),
                    prepared_date = table.Column<DateOnly>(type: "date", nullable: false),
                    approved_by_id = table.Column<int>(type: "int", nullable: true),
                    approval_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manpower_plans", x => x.Id);
                    table.CheckConstraint("ck_manpower_plans_year", "[year] BETWEEN 2000 AND 2100");
                    table.ForeignKey(
                        name: "FK_manpower_plans_workers_approved_by_id",
                        column: x => x.approved_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manpower_plans_workers_prepared_by_id",
                        column: x => x.prepared_by_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resignation_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    worker_id = table.Column<int>(type: "int", nullable: false),
                    father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    department_id = table.Column<int>(type: "int", nullable: false),
                    job_title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    request_date = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: false),
                    voluntary_declaration = table.Column<bool>(type: "bit", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    hr_manager_id = table.Column<int>(type: "int", nullable: true),
                    hr_decision_date = table.Column<DateOnly>(type: "date", nullable: true),
                    general_manager_id = table.Column<int>(type: "int", nullable: true),
                    general_manager_decision_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resignation_requests", x => x.Id);
                    table.CheckConstraint("ck_resignation_requests_dates", "[effective_date] >= [request_date]");
                    table.ForeignKey(
                        name: "FK_resignation_requests_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resignation_requests_workers_general_manager_id",
                        column: x => x.general_manager_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resignation_requests_workers_hr_manager_id",
                        column: x => x.hr_manager_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resignation_requests_workers_worker_id",
                        column: x => x.worker_id,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_file_checklist_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    employee_file_checklist_id = table.Column<int>(type: "int", nullable: false),
                    item_number = table.Column<int>(type: "int", nullable: false),
                    is_present = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_file_checklist_items", x => x.Id);
                    table.CheckConstraint("ck_file_checklist_items_number", "[item_number] >= 1");
                    table.ForeignKey(
                        name: "FK_employee_file_checklist_items_employee_file_checklists_employee_file_checklist_id",
                        column: x => x.employee_file_checklist_id,
                        principalTable: "employee_file_checklists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "employment_contracts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    contract_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    job_application_id = table.Column<int>(type: "int", nullable: true),
                    first_party_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    first_party_father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    first_party_company_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    first_party_id_issue_place = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    first_party_national_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    first_party_address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    second_party_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    second_party_father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    second_party_mother_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    second_party_nationality = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    second_party_id_issue_place = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    second_party_national_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    second_party_address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    daily_working_hours = table.Column<int>(type: "int", nullable: false),
                    weekly_working_hours = table.Column<int>(type: "int", nullable: false),
                    can_transfer_workplace = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employment_contracts", x => x.Id);
                    table.CheckConstraint("ck_employment_contracts_daily_hours", "[daily_working_hours] BETWEEN 1 AND 9");
                    table.CheckConstraint("ck_employment_contracts_dates", "[end_date] > [start_date]");
                    table.CheckConstraint("ck_employment_contracts_weekly_hours", "[weekly_working_hours] BETWEEN 1 AND 48");
                    table.ForeignKey(
                        name: "FK_employment_contracts_job_applications_job_application_id",
                        column: x => x.job_application_id,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "job_application_languages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    job_application_id = table.Column<int>(type: "int", nullable: false),
                    language_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    proficiency = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_application_languages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_application_languages_job_applications_job_application_id",
                        column: x => x.job_application_id,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "probation_contracts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    contract_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    job_application_id = table.Column<int>(type: "int", nullable: true),
                    first_party_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    first_party_father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    first_party_mother_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    first_party_national_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    first_party_birth = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    first_party_registry_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    first_party_address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    first_party_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    second_party_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    second_party_father_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    second_party_mother_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    second_party_national_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    second_party_birth = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    second_party_registry_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    second_party_address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    second_party_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_contracts", x => x.Id);
                    table.CheckConstraint("ck_probation_contracts_dates", "[end_date] >= [start_date]");
                    table.ForeignKey(
                        name: "FK_probation_contracts_job_applications_job_application_id",
                        column: x => x.job_application_id,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "manpower_plan_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    manpower_plan_id = table.Column<int>(type: "int", nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: false),
                    existing_count = table.Column<int>(type: "int", nullable: false),
                    needed_count = table.Column<int>(type: "int", nullable: false),
                    required_competencies = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    need_timing = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manpower_plan_lines", x => x.Id);
                    table.CheckConstraint("ck_manpower_plan_lines_existing", "[existing_count] >= 0");
                    table.CheckConstraint("ck_manpower_plan_lines_needed", "[needed_count] >= 0");
                    table.ForeignKey(
                        name: "FK_manpower_plan_lines_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manpower_plan_lines_manpower_plans_manpower_plan_id",
                        column: x => x.manpower_plan_id,
                        principalTable: "manpower_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_employee_file_checklist_items_employee_file_checklist_id_item_number",
                table: "employee_file_checklist_items",
                columns: new[] { "employee_file_checklist_id", "item_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employee_file_checklists_review_date",
                table: "employee_file_checklists",
                column: "review_date");

            migrationBuilder.CreateIndex(
                name: "IX_employment_contracts_job_application_id",
                table: "employment_contracts",
                column: "job_application_id");

            migrationBuilder.CreateIndex(
                name: "IX_employment_contracts_second_party_national_number",
                table: "employment_contracts",
                column: "second_party_national_number");

            migrationBuilder.CreateIndex(
                name: "IX_employment_contracts_start_date",
                table: "employment_contracts",
                column: "start_date");

            migrationBuilder.CreateIndex(
                name: "IX_job_application_languages_job_application_id",
                table: "job_application_languages",
                column: "job_application_id");

            migrationBuilder.CreateIndex(
                name: "IX_job_applications_application_date",
                table: "job_applications",
                column: "application_date");

            migrationBuilder.CreateIndex(
                name: "IX_leave_requests_department_id",
                table: "leave_requests",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_requests_hr_manager_id",
                table: "leave_requests",
                column: "hr_manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_requests_manager_id",
                table: "leave_requests",
                column: "manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_requests_worker_id_start_date",
                table: "leave_requests",
                columns: new[] { "worker_id", "start_date" });

            migrationBuilder.CreateIndex(
                name: "IX_manpower_plan_lines_department_id",
                table: "manpower_plan_lines",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_manpower_plan_lines_manpower_plan_id_department_id",
                table: "manpower_plan_lines",
                columns: new[] { "manpower_plan_id", "department_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_manpower_plans_approved_by_id",
                table: "manpower_plans",
                column: "approved_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_manpower_plans_prepared_by_id",
                table: "manpower_plans",
                column: "prepared_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_manpower_plans_year",
                table: "manpower_plans",
                column: "year",
                unique: true,
                filter: "[is_active] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_probation_contracts_job_application_id",
                table: "probation_contracts",
                column: "job_application_id");

            migrationBuilder.CreateIndex(
                name: "IX_probation_contracts_second_party_national_id",
                table: "probation_contracts",
                column: "second_party_national_id");

            migrationBuilder.CreateIndex(
                name: "IX_probation_contracts_start_date",
                table: "probation_contracts",
                column: "start_date");

            migrationBuilder.CreateIndex(
                name: "IX_resignation_requests_department_id",
                table: "resignation_requests",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_resignation_requests_effective_date",
                table: "resignation_requests",
                column: "effective_date");

            migrationBuilder.CreateIndex(
                name: "IX_resignation_requests_general_manager_id",
                table: "resignation_requests",
                column: "general_manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_resignation_requests_hr_manager_id",
                table: "resignation_requests",
                column: "hr_manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_resignation_requests_worker_id",
                table: "resignation_requests",
                column: "worker_id",
                unique: true,
                filter: "[is_active] = 1 AND [status] <> 4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "employee_file_checklist_items");

            migrationBuilder.DropTable(
                name: "employment_contracts");

            migrationBuilder.DropTable(
                name: "job_application_languages");

            migrationBuilder.DropTable(
                name: "leave_requests");

            migrationBuilder.DropTable(
                name: "manpower_plan_lines");

            migrationBuilder.DropTable(
                name: "probation_contracts");

            migrationBuilder.DropTable(
                name: "resignation_requests");

            migrationBuilder.DropTable(
                name: "employee_file_checklists");

            migrationBuilder.DropTable(
                name: "manpower_plans");

            migrationBuilder.DropTable(
                name: "job_applications");
        }
    }
}
