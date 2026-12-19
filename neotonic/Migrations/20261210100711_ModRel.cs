using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class ModRel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "manufacturing_order_number_seq");

            migrationBuilder.CreateSequence(
                name: "release_order_number_seq");

            migrationBuilder.AlterColumn<long>(
                name: "number",
                table: "release_orders",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR release_order_number_seq",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<int>(
                name: "ManufacturingOrderId",
                table: "release_orders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lot_code",
                table: "products",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "manufacturing_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR manufacturing_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    department_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    lot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    quantity_to_manufacture = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    FillingMaterialId = table.Column<int>(type: "int", nullable: false),
                    filling_material_units = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manufacturing_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_manufacturing_orders_materials_FillingMaterialId",
                        column: x => x.FillingMaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_manufacturing_orders_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "manufacturing_order_material_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturingOrderId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manufacturing_order_material_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_manufacturing_order_material_lines_manufacturing_orders_ManufacturingOrderId",
                        column: x => x.ManufacturingOrderId,
                        principalTable: "manufacturing_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_manufacturing_order_material_lines_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_release_orders_ManufacturingOrderId",
                table: "release_orders",
                column: "ManufacturingOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_order_material_lines_MaterialId",
                table: "manufacturing_order_material_lines",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_order_material_lines_order_material",
                table: "manufacturing_order_material_lines",
                columns: new[] { "ManufacturingOrderId", "MaterialId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_orders_FillingMaterialId",
                table: "manufacturing_orders",
                column: "FillingMaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_orders_lot",
                table: "manufacturing_orders",
                column: "lot",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_manufacturing_orders_number",
                table: "manufacturing_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_manufacturing_orders_ProductId",
                table: "manufacturing_orders",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_release_orders_manufacturing_orders_ManufacturingOrderId",
                table: "release_orders",
                column: "ManufacturingOrderId",
                principalTable: "manufacturing_orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_release_orders_manufacturing_orders_ManufacturingOrderId",
                table: "release_orders");

            migrationBuilder.DropTable(
                name: "manufacturing_order_material_lines");

            migrationBuilder.DropTable(
                name: "manufacturing_orders");

            migrationBuilder.DropIndex(
                name: "IX_release_orders_ManufacturingOrderId",
                table: "release_orders");

            migrationBuilder.DropColumn(
                name: "lot_code",
                table: "products");

            migrationBuilder.DropSequence(
                name: "manufacturing_order_number_seq");

            migrationBuilder.DropSequence(
                name: "release_order_number_seq");

            migrationBuilder.AlterColumn<string>(
                name: "number",
                table: "release_orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValueSql: "NEXT VALUE FOR release_order_number_seq");

            migrationBuilder.AlterColumn<int>(
                name: "ManufacturingOrderId",
                table: "release_orders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");
        }
    }
}
