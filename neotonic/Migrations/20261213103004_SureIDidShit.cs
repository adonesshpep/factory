using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class SureIDidShit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId",
                table: "filling_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_stock_moves_StockMoveId",
                table: "filling_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_uoms_UomId",
                table: "filling_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_manufacturing_orders_ManufacturingOrderId",
                table: "PressReport");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_samples_ManufacturingSampleId",
                table: "PressReport");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_samples_SedimentarySampleId",
                table: "PressReport");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_stock_moves_StockMoveId",
                table: "PressReport");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_uoms_UomId",
                table: "PressReport");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReport_workers_WorkerId",
                table: "PressReport");

            migrationBuilder.DropIndex(
                name: "IX_filling_reports_StockMoveId",
                table: "filling_reports");

            migrationBuilder.DropIndex(
                name: "ix_filling_reports_uom",
                table: "filling_reports");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PressReport",
                table: "PressReport");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "filling_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "filling_reports");

            migrationBuilder.DropColumn(
                name: "humidity_percentage",
                table: "filling_reports");

            migrationBuilder.DropColumn(
                name: "temperature",
                table: "filling_reports");

            migrationBuilder.RenameTable(
                name: "PressReport",
                newName: "PressReports");

            migrationBuilder.RenameColumn(
                name: "sedimentary_weight",
                table: "filling_reports",
                newName: "remaining_sedimentary_weight");

            migrationBuilder.RenameColumn(
                name: "product_weight",
                table: "filling_reports",
                newName: "remaining_product_weight");

            migrationBuilder.RenameColumn(
                name: "impurity_weight",
                table: "filling_reports",
                newName: "remaining_impurity_weight");

            migrationBuilder.RenameIndex(
                name: "IX_PressReport_WorkerId",
                table: "PressReports",
                newName: "IX_PressReports_WorkerId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReport_StockMoveId",
                table: "PressReports",
                newName: "IX_PressReports_StockMoveId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReport_SedimentarySampleId",
                table: "PressReports",
                newName: "IX_PressReports_SedimentarySampleId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReport_ManufacturingSampleId",
                table: "PressReports",
                newName: "IX_PressReports_ManufacturingSampleId");

            migrationBuilder.AddColumn<int>(
                name: "ProtocolId",
                table: "manufacturing_orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ManufacturingOrderId1",
                table: "filling_reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PressReports",
                table: "PressReports",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "filling_report_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FillingReportId = table.Column<int>(type: "int", nullable: false),
                    FillingMaterialUomId = table.Column<int>(type: "int", nullable: false),
                    ProductUomId = table.Column<int>(type: "int", nullable: true),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_report_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_report_lines_filling_reports_FillingReportId",
                        column: x => x.FillingReportId,
                        principalTable: "filling_reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_filling_report_lines_uoms_FillingMaterialUomId",
                        column: x => x.FillingMaterialUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_report_lines_uoms_ProductUomId",
                        column: x => x.ProductUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_orders_ProtocolId",
                table: "manufacturing_orders",
                column: "ProtocolId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_ManufacturingOrderId",
                table: "filling_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_ManufacturingOrderId1",
                table: "filling_reports",
                column: "ManufacturingOrderId1");

            migrationBuilder.CreateIndex(
                name: "IX_filling_report_lines_FillingMaterialUomId",
                table: "filling_report_lines",
                column: "FillingMaterialUomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_report_lines_ProductUomId",
                table: "filling_report_lines",
                column: "ProductUomId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_report_lines_report_uom",
                table: "filling_report_lines",
                columns: new[] { "FillingReportId", "FillingMaterialUomId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId",
                table: "filling_reports",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId1",
                table: "filling_reports",
                column: "ManufacturingOrderId1",
                principalTable: "manufacturing_orders",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_manufacturing_orders_protocols_ProtocolId",
                table: "manufacturing_orders",
                column: "ProtocolId",
                principalTable: "protocols",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_manufacturing_orders_ManufacturingOrderId",
                table: "PressReports",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_samples_ManufacturingSampleId",
                table: "PressReports",
                column: "ManufacturingSampleId",
                principalTable: "samples",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_samples_SedimentarySampleId",
                table: "PressReports",
                column: "SedimentarySampleId",
                principalTable: "samples",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_stock_moves_StockMoveId",
                table: "PressReports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_uoms_UomId",
                table: "PressReports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReports_workers_WorkerId",
                table: "PressReports",
                column: "WorkerId",
                principalTable: "workers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId",
                table: "filling_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId1",
                table: "filling_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_manufacturing_orders_protocols_ProtocolId",
                table: "manufacturing_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_manufacturing_orders_ManufacturingOrderId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_samples_ManufacturingSampleId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_samples_SedimentarySampleId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_stock_moves_StockMoveId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_uoms_UomId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_workers_WorkerId",
                table: "PressReports");

            migrationBuilder.DropTable(
                name: "filling_report_lines");

            migrationBuilder.DropIndex(
                name: "IX_manufacturing_orders_ProtocolId",
                table: "manufacturing_orders");

            migrationBuilder.DropIndex(
                name: "IX_filling_reports_ManufacturingOrderId",
                table: "filling_reports");

            migrationBuilder.DropIndex(
                name: "IX_filling_reports_ManufacturingOrderId1",
                table: "filling_reports");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PressReports",
                table: "PressReports");

            migrationBuilder.DropColumn(
                name: "ProtocolId",
                table: "manufacturing_orders");

            migrationBuilder.DropColumn(
                name: "ManufacturingOrderId1",
                table: "filling_reports");

            migrationBuilder.RenameTable(
                name: "PressReports",
                newName: "PressReport");

            migrationBuilder.RenameColumn(
                name: "remaining_sedimentary_weight",
                table: "filling_reports",
                newName: "sedimentary_weight");

            migrationBuilder.RenameColumn(
                name: "remaining_product_weight",
                table: "filling_reports",
                newName: "product_weight");

            migrationBuilder.RenameColumn(
                name: "remaining_impurity_weight",
                table: "filling_reports",
                newName: "impurity_weight");

            migrationBuilder.RenameIndex(
                name: "IX_PressReports_WorkerId",
                table: "PressReport",
                newName: "IX_PressReport_WorkerId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReports_StockMoveId",
                table: "PressReport",
                newName: "IX_PressReport_StockMoveId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReports_SedimentarySampleId",
                table: "PressReport",
                newName: "IX_PressReport_SedimentarySampleId");

            migrationBuilder.RenameIndex(
                name: "IX_PressReports_ManufacturingSampleId",
                table: "PressReport",
                newName: "IX_PressReport_ManufacturingSampleId");

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "filling_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "filling_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "humidity_percentage",
                table: "filling_reports",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "temperature",
                table: "filling_reports",
                type: "decimal(6,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PressReport",
                table: "PressReport",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_StockMoveId",
                table: "filling_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_reports_uom",
                table: "filling_reports",
                column: "UomId");

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId",
                table: "filling_reports",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_stock_moves_StockMoveId",
                table: "filling_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_filling_reports_uoms_UomId",
                table: "filling_reports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_manufacturing_orders_ManufacturingOrderId",
                table: "PressReport",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_samples_ManufacturingSampleId",
                table: "PressReport",
                column: "ManufacturingSampleId",
                principalTable: "samples",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_samples_SedimentarySampleId",
                table: "PressReport",
                column: "SedimentarySampleId",
                principalTable: "samples",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_stock_moves_StockMoveId",
                table: "PressReport",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_uoms_UomId",
                table: "PressReport",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PressReport_workers_WorkerId",
                table: "PressReport",
                column: "WorkerId",
                principalTable: "workers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
