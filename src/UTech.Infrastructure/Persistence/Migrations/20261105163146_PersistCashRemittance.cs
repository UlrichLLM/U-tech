using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersistCashRemittance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashRemittances",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CashSessionId = table.Column<long>(type: "INTEGER", nullable: false),
                    AmountAr = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedByUserId = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashRemittances", x => x.Id);
                    table.CheckConstraint("CK_CashRemittances_Amount", "AmountAr >= 0");
                    table.ForeignKey(
                        name: "FK_CashRemittances_CashSessions_CashSessionId",
                        column: x => x.CashSessionId,
                        principalTable: "CashSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CashRemittances_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashRemittances_CashSessionId",
                table: "CashRemittances",
                column: "CashSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashRemittances_CreatedByUserId",
                table: "CashRemittances",
                column: "CreatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CashRemittances");
        }
    }
}
