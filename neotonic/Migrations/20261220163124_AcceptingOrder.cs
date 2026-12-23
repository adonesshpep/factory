using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class AcceptingOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "accepting_order_number_seq");

            migrationBuilder.CreateTable(
                name: "accepting_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR accepting_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InventoryId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_accepting_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_accepting_orders_certificates_of_analysis_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "certificates_of_analysis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_accepting_orders_inventories_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "inventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_accepting_orders_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_accepting_orders_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "accepting_order_lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcceptingOrderId = table.Column<int>(type: "int", nullable: false),
                    UomId = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accepting_order_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_accepting_order_lines_accepting_orders_AcceptingOrderId",
                        column: x => x.AcceptingOrderId,
                        principalTable: "accepting_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_accepting_order_lines_uoms_UomId",
                        column: x => x.UomId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_accepting_order_lines_order_uom",
                table: "accepting_order_lines",
                columns: new[] { "AcceptingOrderId", "UomId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accepting_order_lines_UomId",
                table: "accepting_order_lines",
                column: "UomId");

            migrationBuilder.CreateIndex(
                name: "IX_accepting_orders_CertificateId",
                table: "accepting_orders",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_accepting_orders_InventoryId",
                table: "accepting_orders",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_accepting_orders_MaterialId",
                table: "accepting_orders",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_accepting_orders_number",
                table: "accepting_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accepting_orders_ProductId",
                table: "accepting_orders",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accepting_order_lines");

            migrationBuilder.DropTable(
                name: "accepting_orders");

            migrationBuilder.DropSequence(
                name: "accepting_order_number_seq");
        }
    }
}
