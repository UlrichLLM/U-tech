using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Colors",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Hex = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentMethods",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    IsCash = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresReference = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentMethods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShopSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ShopName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    ReceiptColumns = table.Column<int>(type: "INTEGER", nullable: false),
                    AllowNegativeStock = table.Column<bool>(type: "INTEGER", nullable: false),
                    MaxSellerDiscountBp = table.Column<int>(type: "INTEGER", nullable: false),
                    LowStockDefault = table.Column<int>(type: "INTEGER", nullable: false),
                    TaxEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    TaxRateBp = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShopSettings", x => x.Id);
                    table.CheckConstraint("CK_ShopSettings_SingleRow", "Id = 1");
                });

            migrationBuilder.CreateTable(
                name: "SizeScales",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SizeScales", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    SizeScaleId = table.Column<long>(type: "INTEGER", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Categories_SizeScales_SizeScaleId",
                        column: x => x.SizeScaleId,
                        principalTable: "SizeScales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sizes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SizeScaleId = table.Column<long>(type: "INTEGER", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                    Label = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sizes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sizes_SizeScales_SizeScaleId",
                        column: x => x.SizeScaleId,
                        principalTable: "SizeScales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Colors",
                columns: new[] { "Id", "Code", "Hex", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1L, "NOI", null, true, "Noir" },
                    { 2L, "BLA", null, true, "Blanc" },
                    { 3L, "ROU", null, true, "Rouge" },
                    { 4L, "BLE", null, true, "Bleu" },
                    { 5L, "BMA", null, true, "Bleu marine" },
                    { 6L, "VER", null, true, "Vert" },
                    { 7L, "GRI", null, true, "Gris" },
                    { 8L, "BEI", null, true, "Beige" },
                    { 9L, "MAR", null, true, "Marron" },
                    { 10L, "KAK", null, true, "Kaki" },
                    { 11L, "ROS", null, true, "Rose" },
                    { 12L, "JAU", null, true, "Jaune" },
                    { 13L, "ORA", null, true, "Orange" },
                    { 14L, "VIO", null, true, "Violet" }
                });

            migrationBuilder.InsertData(
                table: "PaymentMethods",
                columns: new[] { "Id", "Code", "IsActive", "IsCash", "Name", "RequiresReference", "SortOrder" },
                values: new object[,]
                {
                    { 1L, "CASH", true, true, "Espèces", false, 1 },
                    { 2L, "MVOLA", true, false, "MVola", true, 2 },
                    { 3L, "ORANGE", true, false, "Orange Money", true, 3 },
                    { 4L, "AIRTEL", true, false, "Airtel Money", true, 4 },
                    { 5L, "OTHER", true, false, "Autre", false, 5 }
                });

            migrationBuilder.InsertData(
                table: "ShopSettings",
                columns: new[] { "Id", "AllowNegativeStock", "Currency", "LowStockDefault", "MaxSellerDiscountBp", "ReceiptColumns", "ShopName", "TaxEnabled", "TaxRateBp" },
                values: new object[] { 1, false, "MGA", 2, 0, 42, "U-tech", false, 0 });

            migrationBuilder.InsertData(
                table: "SizeScales",
                columns: new[] { "Id", "Code", "Name" },
                values: new object[,]
                {
                    { 1L, "LETTERS", "Tailles alphabétiques" },
                    { 2L, "WOMEN_FR", "Tailles femme FR" },
                    { 3L, "MEN_PANTS", "Tailles pantalon homme" },
                    { 4L, "JEANS_W", "Tailles jean en pouces" },
                    { 5L, "SHOES_EU", "Pointures EU" },
                    { 6L, "BELT_CM", "Tailles ceinture en cm" },
                    { 7L, "ONE_SIZE", "Taille unique" }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Code", "IsActive", "Name", "SizeScaleId", "SortOrder" },
                values: new object[,]
                {
                    { 1L, "TSH", true, "T-shirts", 1L, 1 },
                    { 2L, "CHM", true, "Chemises", 1L, 2 },
                    { 3L, "POL", true, "Polos", 1L, 3 },
                    { 4L, "PUL", true, "Pulls et sweats", 1L, 4 },
                    { 5L, "VES", true, "Vestes et manteaux", 1L, 5 },
                    { 6L, "PAN", true, "Pantalons", 3L, 6 },
                    { 7L, "JEA", true, "Jeans", 4L, 7 },
                    { 8L, "SHO", true, "Shorts", 1L, 8 },
                    { 9L, "ROB", true, "Robes", 2L, 9 },
                    { 10L, "JUP", true, "Jupes", 2L, 10 },
                    { 11L, "CHS", true, "Chaussures", 5L, 11 },
                    { 12L, "CEI", true, "Ceintures", 6L, 12 },
                    { 13L, "ACC", true, "Accessoires", 7L, 13 }
                });

            migrationBuilder.InsertData(
                table: "Sizes",
                columns: new[] { "Id", "Code", "Label", "SizeScaleId", "SortOrder" },
                values: new object[,]
                {
                    { 1L, "XS", "XS", 1L, 0 },
                    { 2L, "S", "S", 1L, 1 },
                    { 3L, "M", "M", 1L, 2 },
                    { 4L, "L", "L", 1L, 3 },
                    { 5L, "XL", "XL", 1L, 4 },
                    { 6L, "XXL", "XXL", 1L, 5 },
                    { 7L, "3XL", "3XL", 1L, 6 },
                    { 8L, "34", "34", 2L, 0 },
                    { 9L, "36", "36", 2L, 1 },
                    { 10L, "38", "38", 2L, 2 },
                    { 11L, "40", "40", 2L, 3 },
                    { 12L, "42", "42", 2L, 4 },
                    { 13L, "44", "44", 2L, 5 },
                    { 14L, "46", "46", 2L, 6 },
                    { 15L, "48", "48", 2L, 7 },
                    { 16L, "38", "38", 3L, 0 },
                    { 17L, "40", "40", 3L, 1 },
                    { 18L, "42", "42", 3L, 2 },
                    { 19L, "44", "44", 3L, 3 },
                    { 20L, "46", "46", 3L, 4 },
                    { 21L, "48", "48", 3L, 5 },
                    { 22L, "50", "50", 3L, 6 },
                    { 23L, "52", "52", 3L, 7 },
                    { 24L, "28", "28", 4L, 0 },
                    { 25L, "29", "29", 4L, 1 },
                    { 26L, "30", "30", 4L, 2 },
                    { 27L, "31", "31", 4L, 3 },
                    { 28L, "32", "32", 4L, 4 },
                    { 29L, "33", "33", 4L, 5 },
                    { 30L, "34", "34", 4L, 6 },
                    { 31L, "36", "36", 4L, 7 },
                    { 32L, "38", "38", 4L, 8 },
                    { 33L, "40", "40", 4L, 9 },
                    { 34L, "35", "35", 5L, 0 },
                    { 35L, "36", "36", 5L, 1 },
                    { 36L, "37", "37", 5L, 2 },
                    { 37L, "38", "38", 5L, 3 },
                    { 38L, "39", "39", 5L, 4 },
                    { 39L, "40", "40", 5L, 5 },
                    { 40L, "41", "41", 5L, 6 },
                    { 41L, "42", "42", 5L, 7 },
                    { 42L, "43", "43", 5L, 8 },
                    { 43L, "44", "44", 5L, 9 },
                    { 44L, "45", "45", 5L, 10 },
                    { 45L, "46", "46", 5L, 11 },
                    { 46L, "47", "47", 5L, 12 },
                    { 47L, "85", "85", 6L, 0 },
                    { 48L, "90", "90", 6L, 1 },
                    { 49L, "95", "95", 6L, 2 },
                    { 50L, "100", "100", 6L, 3 },
                    { 51L, "105", "105", 6L, 4 },
                    { 52L, "110", "110", 6L, 5 },
                    { 53L, "115", "115", 6L, 6 },
                    { 54L, "120", "120", 6L, 7 },
                    { 55L, "TU", "TU", 7L, 0 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Code",
                table: "Categories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_SizeScaleId",
                table: "Categories",
                column: "SizeScaleId");

            migrationBuilder.CreateIndex(
                name: "IX_Colors_Code",
                table: "Colors",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentMethods_Code",
                table: "PaymentMethods",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sizes_SizeScaleId_Code",
                table: "Sizes",
                columns: new[] { "SizeScaleId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SizeScales_Code",
                table: "SizeScales",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Colors");

            migrationBuilder.DropTable(
                name: "PaymentMethods");

            migrationBuilder.DropTable(
                name: "ShopSettings");

            migrationBuilder.DropTable(
                name: "Sizes");

            migrationBuilder.DropTable(
                name: "SizeScales");
        }
    }
}
