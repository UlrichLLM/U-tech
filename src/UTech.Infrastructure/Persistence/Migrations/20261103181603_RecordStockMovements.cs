using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordStockMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StockMovements",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VariantId = table.Column<long>(type: "INTEGER", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                    QuantityDelta = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitCostAr = table.Column<long>(type: "INTEGER", nullable: true),
                    Reason = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    ReferenceType = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    ReferenceId = table.Column<long>(type: "INTEGER", nullable: true),
                    UserId = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    BusinessDate = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovements", x => x.Id);
                    table.CheckConstraint("CK_StockMovements_AdjustmentReason", "Type <> 'Adjustment' OR (Reason IS NOT NULL AND length(trim(Reason)) BETWEEN 5 AND 250)");
                    table.CheckConstraint("CK_StockMovements_QuantityDelta_NonZero", "QuantityDelta <> 0");
                    table.CheckConstraint("CK_StockMovements_Type", "Type IN ('Initial', 'Receipt', 'Sale', 'SaleCancellation', 'Adjustment', 'Return')");
                    table.CheckConstraint(
                        "CK_StockMovements_TypeQuantity",
                        "(Type IN ('Initial', 'Receipt', 'SaleCancellation', 'Return') AND QuantityDelta > 0) OR (Type = 'Sale' AND QuantityDelta < 0) OR (Type = 'Adjustment' AND QuantityDelta <> 0)");
                    table.CheckConstraint("CK_StockMovements_ReasonLength", "Reason IS NULL OR length(Reason) <= 250");
                    table.CheckConstraint("CK_StockMovements_ReferencePair", "(ReferenceType IS NULL AND ReferenceId IS NULL) OR (ReferenceType IS NOT NULL AND ReferenceId IS NOT NULL)");
                    table.CheckConstraint("CK_StockMovements_UnitCostAr_NonNegative", "UnitCostAr IS NULL OR UnitCostAr >= 0");
                    table.ForeignKey(
                        name: "FK_StockMovements_ProductVariants_VariantId",
                        column: x => x.VariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_UserId",
                table: "StockMovements",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_VariantId_CreatedAtUtc",
                table: "StockMovements",
                columns: new[] { "VariantId", "CreatedAtUtc" });

            migrationBuilder.Sql(
                """
                CREATE TRIGGER "TR_StockMovements_NoUpdate"
                BEFORE UPDATE ON "StockMovements"
                BEGIN
                    SELECT RAISE(ABORT, 'Stock movements are append-only.');
                END;
                """);
            migrationBuilder.Sql(
                """
                CREATE TRIGGER "TR_StockMovements_NoDelete"
                BEFORE DELETE ON "StockMovements"
                BEGIN
                    SELECT RAISE(ABORT, 'Stock movements are append-only.');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS \"TR_StockMovements_NoUpdate\";");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS \"TR_StockMovements_NoDelete\";");
            migrationBuilder.DropTable(
                name: "StockMovements");
        }
    }
}
