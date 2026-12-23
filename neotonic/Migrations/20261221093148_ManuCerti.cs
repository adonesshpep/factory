using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class ManuCerti : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "manufacturing_certificate_number_seq");

            migrationBuilder.CreateTable(
                name: "manufacturing_certificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR manufacturing_certificate_number_seq"),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    SampleId = table.Column<int>(type: "int", nullable: false),
                    sample_type = table.Column<int>(type: "int", nullable: false),
                    StepId = table.Column<int>(type: "int", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    result = table.Column<int>(type: "int", nullable: false),
                    rejection_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manufacturing_certificates", x => x.Id);
                    table.CheckConstraint("ck_manufacturing_certificates_rejection", "([result] = 0 AND [rejection_reason] IS NULL) OR ([result] = 1 AND [rejection_reason] IS NULL) OR ([result] = 2 AND [rejection_reason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_manufacturing_certificates_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manufacturing_certificates_samples_SampleId",
                        column: x => x.SampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manufacturing_certificates_steps_StepId",
                        column: x => x.StepId,
                        principalTable: "steps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manufacturing_certificates_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "manufacturing_certificate_fields",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingCertificateId = table.Column<int>(type: "int", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    result = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    match = table.Column<bool>(type: "bit", nullable: false),
                    unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    display_order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manufacturing_certificate_fields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_manufacturing_certificate_fields_manufacturing_certificates_ManufacturingCertificateId",
                        column: x => x.ManufacturingCertificateId,
                        principalTable: "manufacturing_certificates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_certificate_fields_cert",
                table: "manufacturing_certificate_fields",
                column: "ManufacturingCertificateId");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_certificates_mo",
                table: "manufacturing_certificates",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_certificates_number",
                table: "manufacturing_certificates",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_certificates_sample",
                table: "manufacturing_certificates",
                column: "SampleId");

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_certificates_StepId",
                table: "manufacturing_certificates",
                column: "StepId");

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_certificates_WorkerId",
                table: "manufacturing_certificates",
                column: "WorkerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "manufacturing_certificate_fields");

            migrationBuilder.DropTable(
                name: "manufacturing_certificates");

            migrationBuilder.DropSequence(
                name: "manufacturing_certificate_number_seq");
        }
    }
}
