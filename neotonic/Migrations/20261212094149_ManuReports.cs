using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class ManuReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cold_press_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ManufacturingSampleId = table.Column<int>(type: "int", nullable: false),
                    SedimentarySampleId = table.Column<int>(type: "int", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cold_press_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_samples_ManufacturingSampleId",
                        column: x => x.ManufacturingSampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_samples_SedimentarySampleId",
                        column: x => x.SedimentarySampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cold_press_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compressing_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ManufacturingSampleId = table.Column<int>(type: "int", nullable: false),
                    compression_duration = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compressing_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compressing_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compressing_reports_samples_ManufacturingSampleId",
                        column: x => x.ManufacturingSampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compressing_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compressing_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compressing_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filling_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filtering_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ManufacturingSampleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filtering_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filtering_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filtering_reports_samples_ManufacturingSampleId",
                        column: x => x.ManufacturingSampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filtering_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filtering_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filtering_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "grinding_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ManufacturingSampleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grinding_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_grinding_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grinding_reports_samples_ManufacturingSampleId",
                        column: x => x.ManufacturingSampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grinding_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grinding_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_grinding_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "layering_reports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_layering_reports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_layering_reports_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_layering_reports_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_layering_reports_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_layering_reports_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PressReport",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    StockMoveId = table.Column<int>(type: "int", nullable: false),
                    temperature = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    humidity_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    impurity_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    sedimentary_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    product_weight = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ManufacturingSampleId = table.Column<int>(type: "int", nullable: false),
                    SedimentarySampleId = table.Column<int>(type: "int", nullable: false),
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PressReport", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PressReport_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PressReport_samples_ManufacturingSampleId",
                        column: x => x.ManufacturingSampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PressReport_samples_SedimentarySampleId",
                        column: x => x.SedimentarySampleId,
                        principalTable: "samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PressReport_stock_moves_StockMoveId",
                        column: x => x.StockMoveId,
                        principalTable: "stock_moves",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PressReport_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PressReport_workers_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "workers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples",
                sql: "sample_type <> 4 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples",
                sql: "sample_type <> 5 OR (UomId IS NOT NULL AND ContractReviewId IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_cold_press_reports_ManufacturingSampleId",
                table: "cold_press_reports",
                column: "ManufacturingSampleId");

            migrationBuilder.CreateIndex(
                name: "ix_cold_press_reports_mo",
                table: "cold_press_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_cold_press_reports_SedimentarySampleId",
                table: "cold_press_reports",
                column: "SedimentarySampleId");

            migrationBuilder.CreateIndex(
                name: "IX_cold_press_reports_StockMoveId",
                table: "cold_press_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_cold_press_reports_uom",
                table: "cold_press_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_cold_press_reports_WorkerId",
                table: "cold_press_reports",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_compressing_reports_ManufacturingSampleId",
                table: "compressing_reports",
                column: "ManufacturingSampleId");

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
                name: "IX_compressing_reports_WorkerId",
                table: "compressing_reports",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_reports_mo",
                table: "filling_reports",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_StockMoveId",
                table: "filling_reports",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_reports_uom",
                table: "filling_reports",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_reports_WorkerId",
                table: "filling_reports",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_filtering_reports_ManufacturingSampleId",
                table: "filtering_reports",
                column: "ManufacturingSampleId");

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
                name: "IX_filtering_reports_WorkerId",
                table: "filtering_reports",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "IX_grinding_reports_ManufacturingSampleId",
                table: "grinding_reports",
                column: "ManufacturingSampleId");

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
                name: "IX_grinding_reports_WorkerId",
                table: "grinding_reports",
                column: "WorkerId");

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
                name: "IX_layering_reports_WorkerId",
                table: "layering_reports",
                column: "WorkerId");

            migrationBuilder.CreateIndex(
                name: "ix_press_reports_mo",
                table: "PressReport",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "ix_press_reports_uom",
                table: "PressReport",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_PressReport_ManufacturingSampleId",
                table: "PressReport",
                column: "ManufacturingSampleId");

            migrationBuilder.CreateIndex(
                name: "IX_PressReport_SedimentarySampleId",
                table: "PressReport",
                column: "SedimentarySampleId");

            migrationBuilder.CreateIndex(
                name: "IX_PressReport_StockMoveId",
                table: "PressReport",
                column: "StockMoveId");

            migrationBuilder.CreateIndex(
                name: "IX_PressReport_WorkerId",
                table: "PressReport",
                column: "WorkerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cold_press_reports");

            migrationBuilder.DropTable(
                name: "compressing_reports");

            migrationBuilder.DropTable(
                name: "filling_reports");

            migrationBuilder.DropTable(
                name: "filtering_reports");

            migrationBuilder.DropTable(
                name: "grinding_reports");

            migrationBuilder.DropTable(
                name: "layering_reports");

            migrationBuilder.DropTable(
                name: "PressReport");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_manufacturing",
                table: "samples");

            migrationBuilder.DropCheckConstraint(
                name: "ck_samples_link_sedimentary",
                table: "samples");
        }
    }
}
