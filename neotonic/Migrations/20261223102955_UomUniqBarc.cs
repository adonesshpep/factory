using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class UomUniqBarc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_uoms_barcode",
                table: "uoms");

            migrationBuilder.DropIndex(
                name: "ix_uoms_number",
                table: "uoms");

            migrationBuilder.CreateIndex(
                name: "ix_uoms_barcode_kind",
                table: "uoms",
                columns: new[] { "barcode", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_uoms_kind_number",
                table: "uoms",
                columns: new[] { "kind", "number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_uoms_barcode_kind",
                table: "uoms");

            migrationBuilder.DropIndex(
                name: "ix_uoms_kind_number",
                table: "uoms");

            migrationBuilder.CreateIndex(
                name: "ix_uoms_barcode",
                table: "uoms",
                column: "barcode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_uoms_number",
                table: "uoms",
                column: "number",
                unique: true);
        }
    }
}
