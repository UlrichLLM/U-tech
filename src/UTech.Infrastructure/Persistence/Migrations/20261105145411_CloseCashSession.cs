using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UTech.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CloseCashSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CashCountedAr",
                table: "CashSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CashExpectedAr",
                table: "CashSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAtUtc",
                table: "CashSessions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FloatLeftAr",
                table: "CashSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RemittanceAr",
                table: "CashSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "VarianceAr",
                table: "CashSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VarianceReason",
                table: "CashSessions",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CashSessions_ClosureData",
                table: "CashSessions",
                sql: "Status <> 'Closed' OR (ClosedAtUtc IS NOT NULL AND CashCountedAr >= 0 AND CashExpectedAr >= 0 AND VarianceAr = CashCountedAr - CashExpectedAr AND length(trim(COALESCE(VarianceReason, ''))) BETWEEN 0 AND 250 AND FloatLeftAr >= 0 AND FloatLeftAr <= CashCountedAr AND RemittanceAr = CashCountedAr - FloatLeftAr)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CashSessions_ClosureData",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "CashCountedAr",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "CashExpectedAr",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "ClosedAtUtc",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "FloatLeftAr",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "RemittanceAr",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "VarianceAr",
                table: "CashSessions");

            migrationBuilder.DropColumn(
                name: "VarianceReason",
                table: "CashSessions");
        }
    }
}
