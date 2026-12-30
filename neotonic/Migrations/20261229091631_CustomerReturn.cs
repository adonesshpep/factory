using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class CustomerReturn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "customer_return_order_number_seq");

            migrationBuilder.CreateTable(
                name: "customer_return_orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR customer_return_order_number_seq"),
                    order_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MemoOutId = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    TransferOrderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_return_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_return_orders_memo_outs_MemoOutId",
                        column: x => x.MemoOutId,
                        principalTable: "memo_outs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_return_orders_transfer_orders_TransferOrderId",
                        column: x => x.TransferOrderId,
                        principalTable: "transfer_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_return_orders_MemoOutId",
                table: "customer_return_orders",
                column: "MemoOutId");

            migrationBuilder.CreateIndex(
                name: "ix_customer_return_orders_number",
                table: "customer_return_orders",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_return_orders_transfer_order",
                table: "customer_return_orders",
                column: "TransferOrderId",
                unique: true,
                filter: "[TransferOrderId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_return_orders");

            migrationBuilder.DropSequence(
                name: "customer_return_order_number_seq");
        }
    }
}
