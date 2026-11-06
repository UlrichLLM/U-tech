using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductWholesalePrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "WholesalePriceAr",
                table: "Products",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.Sql(
                """UPDATE "Products" SET "WholesalePriceAr" = "SalePriceAr";""");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_WholesalePriceAr_NonNegative",
                table: "Products",
                sql: "WholesalePriceAr >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_WholesalePriceAr_NonNegative",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WholesalePriceAr",
                table: "Products");
        }
    }
}
