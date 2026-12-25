using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class FillHavingCerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "filling_certificate_number_seq");

            migrationBuilder.AddColumn<int>(
                name: "FillingCertificateId",
                table: "purchase_orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "filling_certificates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR filling_certificate_number_seq"),
                    SampleId = table.Column<int>(type: "int", nullable: false),
                    match_specifications = table.Column<bool>(type: "bit", nullable: true),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_certificates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_certificates_samples_SampleId",
                        column: x => x.SampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_FillingCertificateId",
                table: "purchase_orders",
                column: "FillingCertificateId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_certificates_number",
                table: "filling_certificates",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_filling_certificates_sample",
                table: "filling_certificates",
                column: "SampleId");

            migrationBuilder.AddForeignKey(
                name: "FK_purchase_orders_filling_certificates_FillingCertificateId",
                table: "purchase_orders",
                column: "FillingCertificateId",
                principalTable: "filling_certificates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_purchase_orders_filling_certificates_FillingCertificateId",
                table: "purchase_orders");

            migrationBuilder.DropTable(
                name: "filling_certificates");

            migrationBuilder.DropIndex(
                name: "IX_purchase_orders_FillingCertificateId",
                table: "purchase_orders");

            migrationBuilder.DropColumn(
                name: "FillingCertificateId",
                table: "purchase_orders");

            migrationBuilder.DropSequence(
                name: "filling_certificate_number_seq");
        }
    }
}
