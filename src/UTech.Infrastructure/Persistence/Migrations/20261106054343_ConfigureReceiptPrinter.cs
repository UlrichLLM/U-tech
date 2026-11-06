using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureReceiptPrinter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PrinterDotNetCodePage",
                table: "ShopSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 858);

            migrationBuilder.AddColumn<int>(
                name: "PrinterEscPosCodePageIndex",
                table: "ShopSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 19);

            migrationBuilder.AddColumn<string>(
                name: "PrinterName",
                table: "ShopSettings",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ShopSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "PrinterDotNetCodePage", "PrinterEscPosCodePageIndex", "PrinterName" },
                values: new object[] { 858, 19, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrinterDotNetCodePage",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "PrinterEscPosCodePageIndex",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "PrinterName",
                table: "ShopSettings");
        }
    }
}
