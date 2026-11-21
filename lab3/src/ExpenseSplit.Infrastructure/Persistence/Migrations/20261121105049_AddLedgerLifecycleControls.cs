using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseSplit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLedgerLifecycleControls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ledger_lifecycle_holds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    HoldType = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ReleasedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReleasedByUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_lifecycle_holds", x => x.Id);
                    table.CheckConstraint("CK_ledger_lifecycle_holds_active_release", "`Status` <> 'Active' OR (`ReleasedAtUtc` IS NULL AND `ReleasedByUserId` IS NULL)");
                    table.CheckConstraint("CK_ledger_lifecycle_holds_expiry_order", "`ExpiresAtUtc` IS NULL OR `ExpiresAtUtc` > `CreatedAtUtc`");
                    table.CheckConstraint("CK_ledger_lifecycle_holds_release_order", "`ReleasedAtUtc` IS NULL OR `ReleasedAtUtc` >= `CreatedAtUtc`");
                    table.CheckConstraint("CK_ledger_lifecycle_holds_released_fields", "`Status` <> 'Released' OR (`ReleasedAtUtc` IS NOT NULL AND `ReleasedByUserId` IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ledger_lifecycle_holds_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_lifecycle_holds_user_accounts_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledger_lifecycle_holds_user_accounts_ReleasedByUserId",
                        column: x => x.ReleasedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledger_ownership_transfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    FromMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ToMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PendingLedgerId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_ownership_transfers", x => x.Id);
                    table.CheckConstraint("CK_ledger_ownership_transfers_distinct_members", "`FromMembershipId` <> `ToMembershipId`");
                    table.CheckConstraint("CK_ledger_ownership_transfers_expiry_order", "`ExpiresAtUtc` > `RequestedAtUtc`");
                    table.CheckConstraint("CK_ledger_ownership_transfers_resolved_state", "(`Status` = 'Pending' AND `ResolvedAtUtc` IS NULL) OR (`Status` <> 'Pending' AND `ResolvedAtUtc` IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ledger_ownership_transfers_ledger_memberships_FromMembership~",
                        column: x => x.FromMembershipId,
                        principalTable: "ledger_memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_ownership_transfers_ledger_memberships_ToMembershipId",
                        column: x => x.ToMembershipId,
                        principalTable: "ledger_memberships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_ownership_transfers_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_lifecycle_holds_CreatedByUserId",
                table: "ledger_lifecycle_holds",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_lifecycle_holds_LedgerId_Status_ExpiresAtUtc",
                table: "ledger_lifecycle_holds",
                columns: new[] { "LedgerId", "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_lifecycle_holds_ReleasedByUserId",
                table: "ledger_lifecycle_holds",
                column: "ReleasedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_FromMembershipId",
                table: "ledger_ownership_transfers",
                column: "FromMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_Status",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_ToMembershipId",
                table: "ledger_ownership_transfers",
                column: "ToMembershipId");

            migrationBuilder.CreateIndex(
                name: "UX_ledger_ownership_transfers_pending",
                table: "ledger_ownership_transfers",
                column: "PendingLedgerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ledger_lifecycle_holds");

            migrationBuilder.DropTable(
                name: "ledger_ownership_transfers");
        }
    }
}
