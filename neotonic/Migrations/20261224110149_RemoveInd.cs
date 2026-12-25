using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class RemoveInd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_filling_report_lines_report_uom",
                table: "filling_report_lines");

            migrationBuilder.CreateIndex(
                name: "ix_filling_report_lines_report_uom",
                table: "filling_report_lines",
                columns: new[] { "FillingReportId", "FillingMaterialUomId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_filling_report_lines_report_uom",
                table: "filling_report_lines");

            migrationBuilder.CreateIndex(
                name: "ix_filling_report_lines_report_uom",
                table: "filling_report_lines",
                columns: new[] { "FillingReportId", "FillingMaterialUomId" },
                unique: true);
        }
    }
}
