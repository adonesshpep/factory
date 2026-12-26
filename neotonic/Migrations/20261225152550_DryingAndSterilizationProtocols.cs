using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace neotonic.Migrations
{
    /// <inheritdoc />
    public partial class DryingAndSterilizationProtocols : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "drying_kind",
                table: "drying_reports");

            migrationBuilder.AddColumn<int>(
                name: "ProtocolId",
                table: "sterilization_reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProtocolId",
                table: "drying_reports",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_sterilization_reports_ProtocolId",
                table: "sterilization_reports",
                column: "ProtocolId");

            migrationBuilder.CreateIndex(
                name: "IX_drying_reports_ProtocolId",
                table: "drying_reports",
                column: "ProtocolId");

            migrationBuilder.AddForeignKey(
                name: "FK_drying_reports_protocols_ProtocolId",
                table: "drying_reports",
                column: "ProtocolId",
                principalTable: "protocols",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sterilization_reports_protocols_ProtocolId",
                table: "sterilization_reports",
                column: "ProtocolId",
                principalTable: "protocols",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_drying_reports_protocols_ProtocolId",
                table: "drying_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_sterilization_reports_protocols_ProtocolId",
                table: "sterilization_reports");

            migrationBuilder.DropIndex(
                name: "IX_sterilization_reports_ProtocolId",
                table: "sterilization_reports");

            migrationBuilder.DropIndex(
                name: "IX_drying_reports_ProtocolId",
                table: "drying_reports");

            migrationBuilder.DropColumn(
                name: "ProtocolId",
                table: "sterilization_reports");

            migrationBuilder.DropColumn(
                name: "ProtocolId",
                table: "drying_reports");

            migrationBuilder.AddColumn<string>(
                name: "drying_kind",
                table: "drying_reports",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");
        }
    }
}
