using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class PerStepReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cold_press_reports_stock_moves_StockMoveId",
                table: "cold_press_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_cold_press_reports_uoms_UomId",
                table: "cold_press_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_compressing_reports_stock_moves_StockMoveId",
                table: "compressing_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_compressing_reports_uoms_UomId",
                table: "compressing_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_filtering_reports_stock_moves_StockMoveId",
                table: "filtering_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_filtering_reports_uoms_UomId",
                table: "filtering_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_grinding_reports_stock_moves_StockMoveId",
                table: "grinding_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_grinding_reports_uoms_UomId",
                table: "grinding_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_layering_reports_stock_moves_StockMoveId",
                table: "layering_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_layering_reports_uoms_UomId",
                table: "layering_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_stock_moves_StockMoveId",
                table: "PressReports");

            migrationBuilder.DropForeignKey(
                name: "FK_PressReports_uoms_UomId",
                table: "PressReports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_delivery",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_preparing",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_supplier",
                table: "samples");

            migrationBuilder.DropIndex(
                name: "ix_press_reports_mo",
                table: "PressReports");

            migrationBuilder.DropIndex(
                name: "ix_press_reports_uom",
                table: "PressReports");

            migrationBuilder.DropIndex(
                name: "IX_PressReports_StockMoveId",
                table: "PressReports");

            migrationBuilder.DropIndex(
                name: "ix_layering_reports_mo",
                table: "layering_reports");

            migrationBuilder.DropIndex(
                name: "IX_layering_reports_StockMoveId",
                table: "layering_reports");

            migrationBuilder.DropIndex(
                name: "ix_layering_reports_uom",
                table: "layering_reports");

            migrationBuilder.DropIndex(
                name: "ix_grinding_reports_mo",
                table: "grinding_reports");

            migrationBuilder.DropIndex(
                name: "IX_grinding_reports_StockMoveId",
                table: "grinding_reports");

            migrationBuilder.DropIndex(
                name: "ix_grinding_reports_uom",
                table: "grinding_reports");

            migrationBuilder.DropIndex(
                name: "ix_filtering_reports_mo",
                table: "filtering_reports");

            migrationBuilder.DropIndex(
                name: "IX_filtering_reports_StockMoveId",
                table: "filtering_reports");

            migrationBuilder.DropIndex(
                name: "ix_filtering_reports_uom",
                table: "filtering_reports");

            migrationBuilder.DropIndex(
                name: "ix_compressing_reports_mo",
                table: "compressing_reports");

            migrationBuilder.DropIndex(
                name: "IX_compressing_reports_StockMoveId",
                table: "compressing_reports");

            migrationBuilder.DropIndex(
                name: "ix_compressing_reports_uom",
                table: "compressing_reports");

            migrationBuilder.DropIndex(
                name: "ix_cold_press_reports_mo",
                table: "cold_press_reports");

            migrationBuilder.DropIndex(
                name: "IX_cold_press_reports_StockMoveId",
                table: "cold_press_reports");

            migrationBuilder.DropIndex(
                name: "ix_cold_press_reports_uom",
                table: "cold_press_reports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "PressReports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "PressReports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "layering_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "layering_reports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "grinding_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "grinding_reports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "filtering_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "filtering_reports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "compressing_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "compressing_reports");

            migrationBuilder.DropColumn(
                name: "StockMoveId",
                table: "cold_press_reports");

            migrationBuilder.DropColumn(
                name: "UomId",
                table: "cold_press_reports");

            migrationBuilder.AddColumn<int>(
                name: "ManufacturingOrderId",
                table: "samples",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_samples_ManufacturingOrderId",
                table: "samples",
                column: "ManufacturingOrderId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_delivery",
                table: "samples",
                sql: "sample_type <> 2 OR (UomId IS NOT NULL AND ContractReviewId IS NULL AND ManufacturingOrderId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples",
                sql: "sample_type <> 4 OR (ManufacturingOrderId IS NOT NULL AND UomId IS NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_preparing",
                table: "samples",
                sql: "sample_type <> 3 OR (UomId IS NOT NULL AND ContractReviewId IS NULL AND ManufacturingOrderId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples",
                sql: "sample_type <> 5 OR (ManufacturingOrderId IS NOT NULL AND UomId IS NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_supplier",
                table: "samples",
                sql: "sample_type <> 1 OR (ContractReviewId IS NOT NULL AND UomId IS NULL AND ManufacturingOrderId IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_press_reports_mo",
                table: "PressReports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_layering_reports_mo",
                table: "layering_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_grinding_reports_mo",
                table: "grinding_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_filtering_reports_mo",
                table: "filtering_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_compressing_reports_mo",
                table: "compressing_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cold_press_reports_mo",
                table: "cold_press_reports",
                column: "ManufacturingOrderId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_samples_manufacturing_orders_ManufacturingOrderId",
                table: "samples",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_samples_manufacturing_orders_ManufacturingOrderId",
                table: "samples");

            migrationBuilder.DropIndex(
                name: "IX_samples_ManufacturingOrderId",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_delivery",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_preparing",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_supplier",
                table: "samples");

            migrationBuilder.DropIndex(
                name: "ix_press_reports_mo",
                table: "PressReports");

            migrationBuilder.DropIndex(
                name: "ix_layering_reports_mo",
                table: "layering_reports");

            migrationBuilder.DropIndex(
                name: "ix_grinding_reports_mo",
                table: "grinding_reports");

            migrationBuilder.DropIndex(
                name: "ix_filtering_reports_mo",
                table: "filtering_reports");

            migrationBuilder.DropIndex(
                name: "ix_compressing_reports_mo",
                table: "compressing_reports");

            migrationBuilder.DropIndex(
                name: "ix_cold_press_reports_mo",
                table: "cold_press_reports");

            migrationBuilder.DropColumn(
                name: "ManufacturingOrderId",
                table: "samples");

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "PressReports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "PressReports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "layering_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "layering_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "grinding_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "grinding_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "filtering_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "filtering_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "compressing_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "compressing_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StockMoveId",
                table: "cold_press_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UomId",
                table: "cold_press_reports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_delivery",
                table: "samples",
                sql: "sample_type <> 2 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples",
                sql: "sample_type <> 4 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_preparing",
                table: "samples",
                sql: "sample_type <> 3 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples",
                sql: "sample_type <> 5 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_supplier",
                table: "samples",
                sql: "sample_type <> 1 OR (ContractReviewId IS NOT NULL AND UomId IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_press_reports_mo",
                table: "PressReports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "ix_press_reports_uom",
                table: "PressReports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_PressReports_StockMoveId",
                table: "PressReports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_layering_reports_mo",
                table: "layering_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_layering_reports_StockMoveId",
                table: "layering_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_layering_reports_uom",
                table: "layering_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "ix_grinding_reports_mo",
                table: "grinding_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_grinding_reports_StockMoveId",
                table: "grinding_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_grinding_reports_uom",
                table: "grinding_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "ix_filtering_reports_mo",
                table: "filtering_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_filtering_reports_StockMoveId",
                table: "filtering_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_filtering_reports_uom",
                table: "filtering_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "ix_compressing_reports_mo",
                table: "compressing_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_compressing_reports_StockMoveId",
                table: "compressing_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_compressing_reports_uom",
                table: "compressing_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "ix_cold_press_reports_mo",
                table: "cold_press_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_cold_press_reports_StockMoveId",
                table: "cold_press_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_cold_press_reports_uom",
                table: "cold_press_reports",
                column: "UomId");

            migrationBuilder.AddForeignKey(
                name: "FK_cold_press_reports_stock_moves_StockMoveId",
                table: "cold_press_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_cold_press_reports_uoms_UomId",
                table: "cold_press_reports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compressing_reports_stock_moves_StockMoveId",
                table: "compressing_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_compressing_reports_uoms_UomId",
                table: "compressing_reports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_filtering_reports_stock_moves_StockMoveId",
                table: "filtering_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_filtering_reports_uoms_UomId",
                table: "filtering_reports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_grinding_reports_stock_moves_StockMoveId",
                table: "grinding_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_grinding_reports_uoms_UomId",
                table: "grinding_reports",
                column: "UomId",
                principalTable: "uoms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_layering_reports_stock_moves_StockMoveId",
                table: "layering_reports",
                column: "StockMoveId",
                principalTable: "stock_moves",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_layering_reports_uoms_UomId",
                table: "layering_reports",
                column: "UomId",
                principalTable: "uoms",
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
        }
    }
}
