using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class FixI : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_samples_number",
                table: "samples");

            migrationBuilder.CreateIndex(
                name: "ix_samples_type_number",
                table: "samples",
                columns: new[] { "sample_type", "number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_samples_type_number",
                table: "samples");

            migrationBuilder.CreateIndex(
                name: "ix_samples_number",
                table: "samples",
                column: "number",
                unique: true);
        }
    }
}
