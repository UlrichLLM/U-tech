using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmCashRemittance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ConfirmedAtUtc",
                table: "CashRemittances",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ConfirmedByUserId",
                table: "CashRemittances",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashRemittances_ConfirmedByUserId",
                table: "CashRemittances",
                column: "ConfirmedByUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CashRemittances_Confirmation",
                table: "CashRemittances",
                sql: "(ConfirmedByUserId IS NULL AND ConfirmedAtUtc IS NULL) OR (ConfirmedByUserId IS NOT NULL AND ConfirmedAtUtc IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_CashRemittances_Users_ConfirmedByUserId",
                table: "CashRemittances",
                column: "ConfirmedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashRemittances_Users_ConfirmedByUserId",
                table: "CashRemittances");

            migrationBuilder.DropIndex(
                name: "IX_CashRemittances_ConfirmedByUserId",
                table: "CashRemittances");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CashRemittances_Confirmation",
                table: "CashRemittances");

            migrationBuilder.DropColumn(
                name: "ConfirmedAtUtc",
                table: "CashRemittances");

            migrationBuilder.DropColumn(
                name: "ConfirmedByUserId",
                table: "CashRemittances");
        }
    }
}
