using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class QuarOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "quarantine_order_number_seq");

            migrationBuilder.CreateTable(
                name: "quarantine_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR quarantine_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InventoryId = table.Column<int>(type: "int", nullable: false),
                    source_zone = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: true),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    CertificateId = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quarantine_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quarantine_orders_certificates_of_analysis_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "certificates_of_analysis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quarantine_orders_inventories_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "inventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quarantine_orders_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_quarantine_orders_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "quarantine_order_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuarantineOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quarantine_order_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quarantine_order_lines_quarantine_orders_QuarantineOrderId",
                        column: x => x.QuarantineOrderId,
                        principalTable: "quarantine_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_quarantine_order_lines_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_quarantine_order_lines_order_uom",
                table: "quarantine_order_lines",
                columns: new[] { "QuarantineOrderId", "UomId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quarantine_order_lines_UomId",
                table: "quarantine_order_lines",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_quarantine_orders_CertificateId",
                table: "quarantine_orders",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_quarantine_orders_InventoryId",
                table: "quarantine_orders",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_quarantine_orders_MaterialId",
                table: "quarantine_orders",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_quarantine_orders_number",
                table: "quarantine_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quarantine_orders_ProductId",
                table: "quarantine_orders",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "quarantine_order_lines");

            migrationBuilder.DropTable(
                name: "quarantine_orders");

            migrationBuilder.DropSequence(
                name: "quarantine_order_number_seq");
        }
    }
}
