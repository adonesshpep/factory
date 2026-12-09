using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class ManuSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "locations",
                columns: new[] { "Id", "code", "InventoryId", "is_active", "kind", "name_ar", "name_en", "sort_order", "zone" },
                values: new object[,]
                {
                    { 921, "V-COLD", null, true, 3, "كبس بارد", "Cold press", 21, null },
                    { 922, "V-PRESS", null, true, 3, "كبس", "Press", 22, null },
                    { 923, "V-LAYER", null, true, 3, "تطبيق طبقات", "Layering", 23, null },
                    { 924, "V-FILT", null, true, 3, "ترشيح", "Filtering", 24, null },
                    { 925, "V-FILL", null, true, 3, "تعبئة", "Filling", 25, null },
                    { 926, "V-GRIND", null, true, 3, "طحن", "Grinding", 26, null },
                    { 927, "V-COMP", null, true, 3, "ضغط", "Compressing", 27, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 921);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 922);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 923);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 924);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 925);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 926);

            migrationBuilder.DeleteData(
                table: "locations",
                keyColumn: "Id",
                keyValue: 927);
        }
    }
}
