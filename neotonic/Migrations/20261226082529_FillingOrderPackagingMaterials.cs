using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class FillingOrderPackagingMaterials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "filling_order_packaging_materials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FillingOrderId = table.Column<int>(type: "int", nullable: false),
                    MaterialId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filling_order_packaging_materials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_filling_order_packaging_materials_filling_orders_FillingOrderId",
                        column: x => x.FillingOrderId,
                        principalTable: "filling_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_filling_order_packaging_materials_materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_filling_order_packaging_materials_MaterialId",
                table: "filling_order_packaging_materials",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "ix_filling_order_packaging_materials_order_material",
                table: "filling_order_packaging_materials",
                columns: new[] { "FillingOrderId", "MaterialId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "filling_order_packaging_materials");
        }
    }
}
