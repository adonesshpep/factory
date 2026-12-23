using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class Changes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "filling_order_number_seq");

            migrationBuilder.AlterColumn<int>(
                name: "MaterialId",
                table: "transfer_orders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ProductId",
                table: "transfer_orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "kind",
                table: "transfer_orders",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "ManufacturingOrderId",
                table: "release_orders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "FillingOrderId",
                table: "release_orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceProductId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "kind",
                table: "products",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "weight",
                table: "products",
                type: "decimal(18,3)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "filling_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR filling_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    department_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SellableProductId = table.Column<int>(type: "int", nullable: false),
                    FillingMaterialId = table.Column<int>(type: "int", nullable: false),
                    filling_material_units = table.Column<int>(type: "int", nullable: false),
                    split = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_orders_materials_FillingMaterialId",
                        column: x => x.FillingMaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_orders_products_SellableProductId",
                        column: x => x.SellableProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filling_order_additional_materials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FillingOrderId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_order_additional_materials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_order_additional_materials_filling_orders_FillingOrderId",
                        column: x => x.FillingOrderId,
                        principalTable: "filling_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_filling_order_additional_materials_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filling_order_fills",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FillingOrderId = table.Column<int>(type: "int", nullable: false),
                    BigUomId = table.Column<int>(type: "int", nullable: false),
                    FillingMaterialUomId = table.Column<int>(type: "int", nullable: false),
                    weight_consumed = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    units_in_pack = table.Column<int>(type: "int", nullable: false),
                    OutputUomId = table.Column<int>(type: "int", nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_order_fills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_order_fills_filling_orders_FillingOrderId",
                        column: x => x.FillingOrderId,
                        principalTable: "filling_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_filling_order_fills_uoms_BigUomId",
                        column: x => x.BigUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_order_fills_uoms_FillingMaterialUomId",
                        column: x => x.FillingMaterialUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_filling_order_fills_uoms_OutputUomId",
                        column: x => x.OutputUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "filling_order_scraps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FillingOrderId = table.Column<int>(type: "int", nullable: false),
                    FillingMaterialUomId = table.Column<int>(type: "int", nullable: false),
                    units = table.Column<int>(type: "int", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    user_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_order_scraps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_order_scraps_filling_orders_FillingOrderId",
                        column: x => x.FillingOrderId,
                        principalTable: "filling_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_filling_order_scraps_uoms_FillingMaterialUomId",
                        column: x => x.FillingMaterialUomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_transfer_orders_ProductId",
                table: "transfer_orders",
                column: "ProductId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_transfer_orders_kind_link",
                table: "transfer_orders",
                sql: "([kind] = 1 AND [MaterialId] IS NOT NULL AND [ProductId] IS NULL) OR ([kind] = 2 AND [ProductId] IS NOT NULL AND [MaterialId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ix_release_orders_filling_order",
                table: "release_orders",
                column: "FillingOrderId");

            migrationBuilder.AddCheckConstraint(
                name: "ck_release_orders_owner",
                table: "release_orders",
                sql: "([ManufacturingOrderId] IS NOT NULL AND [FillingOrderId] IS NULL) OR ([ManufacturingOrderId] IS NULL AND [FillingOrderId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_products_SourceProductId",
                table: "products",
                column: "SourceProductId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_additional_materials_MaterialId",
                table: "filling_order_additional_materials",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_order_additional_materials_order_material",
                table: "filling_order_additional_materials",
                columns: new[] { "FillingOrderId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_fills_BigUomId",
                table: "filling_order_fills",
                column: "BigUomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_fills_FillingMaterialUomId",
                table: "filling_order_fills",
                column: "FillingMaterialUomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_fills_FillingOrderId",
                table: "filling_order_fills",
                column: "FillingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_fills_OutputUomId",
                table: "filling_order_fills",
                column: "OutputUomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_scraps_FillingMaterialUomId",
                table: "filling_order_scraps",
                column: "FillingMaterialUomId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_scraps_FillingOrderId",
                table: "filling_order_scraps",
                column: "FillingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_filling_orders_FillingMaterialId",
                table: "filling_orders",
                column: "FillingMaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_orders_number",
                table: "filling_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_filling_orders_SellableProductId",
                table: "filling_orders",
                column: "SellableProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_products_products_SourceProductId",
                table: "products",
                column: "SourceProductId",
                principalTable: "products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_release_orders_filling_orders_FillingOrderId",
                table: "release_orders",
                column: "FillingOrderId",
                principalTable: "filling_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_transfer_orders_products_ProductId",
                table: "transfer_orders",
                column: "ProductId",
                principalTable: "products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_products_products_SourceProductId",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_release_orders_filling_orders_FillingOrderId",
                table: "release_orders");

            migrationBuilder.DropForeignKey(
                name: "FK_transfer_orders_products_ProductId",
                table: "transfer_orders");

            migrationBuilder.DropTable(
                name: "filling_order_additional_materials");

            migrationBuilder.DropTable(
                name: "filling_order_fills");

            migrationBuilder.DropTable(
                name: "filling_order_scraps");

            migrationBuilder.DropTable(
                name: "filling_orders");

            migrationBuilder.DropIndex(
                name: "IX_transfer_orders_ProductId",
                table: "transfer_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_transfer_orders_kind_link",
                table: "transfer_orders");

            migrationBuilder.DropIndex(
                name: "ix_release_orders_filling_order",
                table: "release_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_release_orders_owner",
                table: "release_orders");

            migrationBuilder.DropIndex(
                name: "IX_products_SourceProductId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "transfer_orders");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "transfer_orders");

            migrationBuilder.DropColumn(
                name: "FillingOrderId",
                table: "release_orders");

            migrationBuilder.DropColumn(
                name: "SourceProductId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "products");

            migrationBuilder.DropColumn(
                name: "weight",
                table: "products");

            migrationBuilder.DropSequence(
                name: "filling_order_number_seq");

            migrationBuilder.AlterColumn<int>(
                name: "MaterialId",
                table: "transfer_orders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "ManufacturingOrderId",
                table: "release_orders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
