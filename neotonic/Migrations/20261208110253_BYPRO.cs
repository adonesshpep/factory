using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class BYPRO : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "inventories",
                columns: new[] { "Id", "code", "is_active", "name_ar", "name_en", "sort_order" },
                values: new object[] { 6, "BYPR", true, "المنتجات الثانوية", "Byproducts", 6 });

            migrationBuilder.InsertData(
                table: "locations",
                columns: new[] { "Id", "code", "InventoryId", "is_active", "kind", "name_ar", "name_en", "sort_order", "zone" },
                values: new object[,]
                {
                    { 61, "BYPR-QUAR", 6, true, 1, "حجر المنتجات الثانوية", "Byproducts quarantine", 16, 1 },
                    { 62, "BYPR-ACC", 6, true, 1, "مقبول المنتجات الثانوية", "Byproducts accepted", 17, 2 },
                    { 63, "BYPR-REJ", 6, true, 1, "مرفوض المنتجات الثانوية", "Byproducts rejected", 18, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 61);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 62);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 63);

            migrationBuilder.DeleteData(
                table: "inventories",
                keyColumn: "Id",
                keyValue: 6);
        }
    }
}
