using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseSplit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSettlementReportEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "settlement_report_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReportId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AmountCents = table.Column<long>(type: "bigint", nullable: false),
                    EntryVersionAtSettlement = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_report_entries", x => x.Id);
                    table.CheckConstraint("CK_settlement_report_entries_amount_positive", "`AmountCents` > 0");
                    table.CheckConstraint("CK_settlement_report_entries_version_nonnegative", "`EntryVersionAtSettlement` >= 0");
                    table.ForeignKey(
                        name: "FK_settlement_report_entries_expense_entries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "expense_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_report_entries_settlement_reports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "settlement_reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_EntryId",
                table: "settlement_report_entries",
                column: "EntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_ReportId",
                table: "settlement_report_entries",
                column: "ReportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "settlement_report_entries");
        }
    }
}
