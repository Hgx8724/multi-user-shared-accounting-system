using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseSplit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MergeMembershipPeriodIntoLedgerMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_rounding_allocation_states_ledger_memberships_MembershipId",
                table: "rounding_allocation_states");

            migrationBuilder.DropTable(
                name: "membership_periods");

            migrationBuilder.DropIndex(
                name: "IX_ledger_memberships_LedgerId_UserId",
                table: "ledger_memberships");

            migrationBuilder.DropColumn(
                name: "MembershipId",
                table: "rounding_allocation_states");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "rounding_allocation_states",
                type: "char(36)",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_rounding_allocation_states_UserId",
                table: "rounding_allocation_states",
                column: "UserId");

            migrationBuilder.AddColumn<DateTime>(
                name: "JoinedAtUtc",
                table: "ledger_memberships",
                type: "datetime(6)",
                nullable: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LeftAtUtc",
                table: "ledger_memberships",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "ledger_memberships",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ActiveUserId",
                table: "ledger_memberships",
                type: "char(36)",
                nullable: true,
                computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `UserId` ELSE NULL END",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_memberships_LedgerId_UserId_JoinedAtUtc",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "UserId", "JoinedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_ledger_memberships_active_user",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "ActiveUserId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ledger_memberships_active_period",
                table: "ledger_memberships",
                sql: "`Status` <> 'Active' OR `LeftAtUtc` IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ledger_memberships_inactive_period",
                table: "ledger_memberships",
                sql: "`Status` <> 'Inactive' OR `LeftAtUtc` IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ledger_memberships_period_order",
                table: "ledger_memberships",
                sql: "`LeftAtUtc` IS NULL OR `LeftAtUtc` >= `JoinedAtUtc`");

            migrationBuilder.AddForeignKey(
                name: "FK_rounding_allocation_states_user_accounts_UserId",
                table: "rounding_allocation_states",
                column: "UserId",
                principalTable: "user_accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_rounding_allocation_states_user_accounts_UserId",
                table: "rounding_allocation_states");

            migrationBuilder.DropIndex(
                name: "IX_ledger_memberships_LedgerId_UserId_JoinedAtUtc",
                table: "ledger_memberships");

            migrationBuilder.DropIndex(
                name: "UX_ledger_memberships_active_user",
                table: "ledger_memberships");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ledger_memberships_active_period",
                table: "ledger_memberships");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ledger_memberships_inactive_period",
                table: "ledger_memberships");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ledger_memberships_period_order",
                table: "ledger_memberships");

            migrationBuilder.DropColumn(
                name: "ActiveUserId",
                table: "ledger_memberships");

            migrationBuilder.DropColumn(
                name: "JoinedAtUtc",
                table: "ledger_memberships");

            migrationBuilder.DropColumn(
                name: "LeftAtUtc",
                table: "ledger_memberships");

            migrationBuilder.DropColumn(
                name: "Role",
                table: "ledger_memberships");

            migrationBuilder.DropIndex(
                name: "IX_rounding_allocation_states_UserId",
                table: "rounding_allocation_states");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "rounding_allocation_states");

            migrationBuilder.AddColumn<Guid>(
                name: "MembershipId",
                table: "rounding_allocation_states",
                type: "char(36)",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_rounding_allocation_states_MembershipId",
                table: "rounding_allocation_states",
                column: "MembershipId");

            migrationBuilder.CreateTable(
                name: "membership_periods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    ActiveMembershipId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `MembershipId` ELSE NULL END", stored: true),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    MembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Role = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_periods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_membership_periods_ledger_memberships_MembershipId",
                        column: x => x.MembershipId,
                        principalTable: "ledger_memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_memberships_LedgerId_UserId",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membership_periods_JoinedAtUtc",
                table: "membership_periods",
                column: "JoinedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_membership_periods_MembershipId_Status",
                table: "membership_periods",
                columns: new[] { "MembershipId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_membership_periods_active",
                table: "membership_periods",
                column: "ActiveMembershipId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_rounding_allocation_states_ledger_memberships_MembershipId",
                table: "rounding_allocation_states",
                column: "MembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
