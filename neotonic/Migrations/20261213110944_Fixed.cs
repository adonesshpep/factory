using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class Fixed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId1",
                table: "filling_reports");

            migrationBuilder.DropIndex(
                name: "IX_filling_reports_ManufacturingOrderId1",
                table: "filling_reports");

            migrationBuilder.DropColumn(
                name: "ManufacturingOrderId1",
                table: "filling_reports");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ManufacturingOrderId1",
                table: "filling_reports",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_ManufacturingOrderId1",
                table: "filling_reports",
                column: "ManufacturingOrderId1");

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId1",
                table: "filling_reports",
                column: "ManufacturingOrderId1",
                principalTable: "manufacturing_orders",
                principalColumn: "Id");
        }
    }
}
