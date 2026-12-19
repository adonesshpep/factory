using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class ModPRo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ImpurityMaterialId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SedimentaryMaterialId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_ImpurityMaterialId",
                table: "products",
                column: "ImpurityMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_products_SedimentaryMaterialId",
                table: "products",
                column: "SedimentaryMaterialId");

            migrationBuilder.AddForeignKey(
                name: "FK_products_materials_ImpurityMaterialId",
                table: "products",
                column: "ImpurityMaterialId",
                principalTable: "materials",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_products_materials_SedimentaryMaterialId",
                table: "products",
                column: "SedimentaryMaterialId",
                principalTable: "materials",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_products_materials_ImpurityMaterialId",
                table: "products");

            migrationBuilder.DropForeignKey(
                name: "FK_products_materials_SedimentaryMaterialId",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_products_ImpurityMaterialId",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_products_SedimentaryMaterialId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "ImpurityMaterialId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "SedimentaryMaterialId",
                table: "products");
        }
    }
}
