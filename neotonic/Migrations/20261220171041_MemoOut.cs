using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class MemoOut : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "memo_detail_uoms");

            migrationBuilder.DropTable(
                name: "memo_details");

            migrationBuilder.DropTable(
                name: "memos");

            migrationBuilder.CreateSequence(
                name: "memo_out_number_seq");

            migrationBuilder.CreateTable(
                name: "memo_outs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR memo_out_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InventoryId = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: true),
                    ProductId = table.Column<int>(type: "int", nullable: true),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    TransferOrderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memo_outs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_memo_outs_inventories_InventoryId",
                        column: x => x.InventoryId,
                        principalTable: "inventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memo_outs_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memo_outs_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memo_outs_transfer_orders_TransferOrderId",
                        column: x => x.TransferOrderId,
                        principalTable: "transfer_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "locations",
                columns: new[] { "Id", "code", "InventoryId", "is_active", "kind", "name_ar", "name_en", "sort_order", "zone" },
                values: new object[] { 905, "VIRT-SOLD", null, true, 2, "مباع", "Sold", 20, null });

            migrationBuilder.CreateIndex(
                name: "IX_memo_outs_InventoryId",
                table: "memo_outs",
                column: "InventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_memo_outs_MaterialId",
                table: "memo_outs",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_memo_outs_number",
                table: "memo_outs",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memo_outs_ProductId",
                table: "memo_outs",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "ix_memo_outs_transfer_order",
                table: "memo_outs",
                column: "TransferOrderId",
                unique: true,
                filter: "[TransferOrderId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "memo_outs");

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 905);

            migrationBuilder.DropSequence(
                name: "memo_out_number_seq");

            migrationBuilder.CreateTable(
                name: "memos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    WorkOrderId = table.Column<int>(type: "int", nullable: true),
                    creation_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    invoice_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    invoice_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    memo_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    number = table.Column<long>(type: "bigint", nullable: false),
                    type_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_memos_suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memos_work_orders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "work_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "memo_details",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaterialId = table.Column<int>(type: "int", nullable: false),
                    MemoId = table.Column<int>(type: "int", nullable: false),
                    country_origin = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    expiry_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    factory_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    lot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    production_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    split_quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memo_details", x => x.Id);
                    table.ForeignKey(
                        name: "FK_memo_details_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_memo_details_memos_MemoId",
                        column: x => x.MemoId,
                        principalTable: "memos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "memo_detail_uoms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemoDetailId = table.Column<int>(type: "int", nullable: false),
                    UOMId = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memo_detail_uoms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_memo_detail_uoms_memo_details_MemoDetailId",
                        column: x => x.MemoDetailId,
                        principalTable: "memo_details",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_memo_detail_uoms_uoms_UOMId",
                        column: x => x.UOMId,
                        principalTable: "uoms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_memo_detail_uoms_detail_uom",
                table: "memo_detail_uoms",
                columns: new[] { "MemoDetailId", "UOMId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memo_detail_uoms_UOMId",
                table: "memo_detail_uoms",
                column: "UOMId");

            migrationBuilder.CreateIndex(
                name: "IX_memo_details_MaterialId",
                table: "memo_details",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_memo_details_memo_material",
                table: "memo_details",
                columns: new[] { "MemoId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "ix_memos_number",
                table: "memos",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_memos_SupplierId",
                table: "memos",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_memos_WorkOrderId",
                table: "memos",
                column: "WorkOrderId");
        }
    }
}
