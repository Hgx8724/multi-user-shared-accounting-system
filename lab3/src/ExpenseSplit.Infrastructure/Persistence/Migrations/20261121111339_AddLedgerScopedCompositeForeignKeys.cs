using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseSplit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLedgerScopedCompositeForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_expense_entries_EntryId",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_ApplicantMembershipId",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_ReviewerMembershipId",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_TargetMembershipId",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_change_records_expense_entries_EntryId",
                table: "change_records");

            migrationBuilder.DropForeignKey(
                name: "FK_exemption_rules_expense_entries_TargetEntryId",
                table: "exemption_rules");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_entries_expense_entries_CorrectionOfEntryId",
                table: "expense_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_entries_ledger_memberships_CreatorMembershipId",
                table: "expense_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_payments_expense_entries_EntryId",
                table: "expense_payments");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_payments_ledger_memberships_PayerMembershipId",
                table: "expense_payments");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_split_plans_expense_entries_EntryId",
                table: "expense_split_plans");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_invitations_ledger_memberships_InvitedByMembershipId",
                table: "ledger_invitations");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_FromMembership~",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_ToMembershipId",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_notifications_expense_entries_EntryId",
                table: "notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_lines_ledger_memberships_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_lines_settlement_reports_ReportId",
                table: "settlement_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_report_entries_expense_entries_EntryId",
                table: "settlement_report_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_report_entries_settlement_reports_ReportId",
                table: "settlement_report_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_reports_ledger_memberships_GeneratedByMembershipId",
                table: "settlement_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_CreditorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_DebtorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_settlement_reports_ReportId",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_split_shares_expense_split_plans_SplitPlanId",
                table: "split_shares");

            migrationBuilder.DropForeignKey(
                name: "FK_split_shares_ledger_memberships_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_split_shares_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_split_shares_SplitPlanId_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_settlement_transfers_CreditorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropIndex(
                name: "IX_settlement_transfers_DebtorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropIndex(
                name: "UX_settlement_transfers_report_parties",
                table: "settlement_transfers");

            migrationBuilder.DropIndex(
                name: "IX_settlement_reports_GeneratedByMembershipId",
                table: "settlement_reports");

            migrationBuilder.DropIndex(
                name: "IX_settlement_report_entries_ReportId",
                table: "settlement_report_entries");

            migrationBuilder.DropIndex(
                name: "IX_settlement_lines_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropIndex(
                name: "IX_settlement_lines_ReportId_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropIndex(
                name: "IX_notifications_EntryId",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_notifications_LedgerId",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_ledger_ownership_transfers_FromMembershipId",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropIndex(
                name: "IX_ledger_ownership_transfers_ToMembershipId",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropIndex(
                name: "IX_ledger_invitations_InvitedByMembershipId",
                table: "ledger_invitations");

            migrationBuilder.DropIndex(
                name: "IX_expense_payments_EntryId_PayerMembershipId",
                table: "expense_payments");

            migrationBuilder.DropIndex(
                name: "IX_expense_payments_PayerMembershipId",
                table: "expense_payments");

            migrationBuilder.DropIndex(
                name: "IX_expense_entries_CorrectionOfEntryId",
                table: "expense_entries");

            migrationBuilder.DropIndex(
                name: "IX_expense_entries_CreatorMembershipId",
                table: "expense_entries");

            migrationBuilder.DropIndex(
                name: "IX_exemption_rules_TargetEntryId_TargetAction",
                table: "exemption_rules");

            migrationBuilder.DropIndex(
                name: "IX_change_records_EntryId_ChangeNo",
                table: "change_records");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_ApplicantMembershipId",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_EntryId_Status",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_ReviewerMembershipId",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_TargetMembershipId_Status",
                table: "approval_requests");

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "split_shares",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "settlement_transfers",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "settlement_report_entries",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "settlement_lines",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "expense_split_plans",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "expense_payments",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddColumn<Guid>(
                name: "LedgerId",
                table: "change_records",
                type: "char(36)",
                nullable: false);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_settlement_reports_LedgerId_Id",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ledger_memberships_LedgerId_Id",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_expense_split_plans_LedgerId_Id",
                table: "expense_split_plans",
                columns: new[] { "LedgerId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_expense_entries_LedgerId_Id",
                table: "expense_entries",
                columns: new[] { "LedgerId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_split_shares_LedgerId_MembershipId",
                table: "split_shares",
                columns: new[] { "LedgerId", "MembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_split_shares_LedgerId_SplitPlanId_MembershipId",
                table: "split_shares",
                columns: new[] { "LedgerId", "SplitPlanId", "MembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_transfers_LedgerId_CreditorMembershipId",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "CreditorMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_transfers_LedgerId_DebtorMembershipId",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "DebtorMembershipId" });

            migrationBuilder.CreateIndex(
                name: "UX_settlement_transfers_report_parties",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "ReportId", "DebtorMembershipId", "CreditorMembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_reports_LedgerId_GeneratedByMembershipId",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "GeneratedByMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_LedgerId_EntryId",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_LedgerId_ReportId",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "ReportId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_lines_LedgerId_MembershipId",
                table: "settlement_lines",
                columns: new[] { "LedgerId", "MembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_lines_LedgerId_ReportId_MembershipId",
                table: "settlement_lines",
                columns: new[] { "LedgerId", "ReportId", "MembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_LedgerId_EntryId",
                table: "notifications",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_FromMembershipId",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "FromMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_ToMembershipId",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "ToMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_invitations_LedgerId_InvitedByMembershipId",
                table: "ledger_invitations",
                columns: new[] { "LedgerId", "InvitedByMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_split_plans_LedgerId_EntryId",
                table: "expense_split_plans",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_payments_LedgerId_EntryId_PayerMembershipId",
                table: "expense_payments",
                columns: new[] { "LedgerId", "EntryId", "PayerMembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expense_payments_LedgerId_PayerMembershipId",
                table: "expense_payments",
                columns: new[] { "LedgerId", "PayerMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_CorrectionOfEntryId",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CorrectionOfEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_CreatorMembershipId",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CreatorMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_exemption_rules_LedgerId_TargetEntryId_TargetAction",
                table: "exemption_rules",
                columns: new[] { "LedgerId", "TargetEntryId", "TargetAction" });

            migrationBuilder.CreateIndex(
                name: "IX_change_records_LedgerId_EntryId_ChangeNo",
                table: "change_records",
                columns: new[] { "LedgerId", "EntryId", "ChangeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_LedgerId_ApplicantMembershipId",
                table: "approval_requests",
                columns: new[] { "LedgerId", "ApplicantMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_LedgerId_EntryId_Status",
                table: "approval_requests",
                columns: new[] { "LedgerId", "EntryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_LedgerId_ReviewerMembershipId",
                table: "approval_requests",
                columns: new[] { "LedgerId", "ReviewerMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_LedgerId_TargetMembershipId_Status",
                table: "approval_requests",
                columns: new[] { "LedgerId", "TargetMembershipId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_expense_entries_LedgerId_EntryId",
                table: "approval_requests",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_ApplicantMembe~",
                table: "approval_requests",
                columns: new[] { "LedgerId", "ApplicantMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_ReviewerMember~",
                table: "approval_requests",
                columns: new[] { "LedgerId", "ReviewerMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_TargetMembersh~",
                table: "approval_requests",
                columns: new[] { "LedgerId", "TargetMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_change_records_expense_entries_LedgerId_EntryId",
                table: "change_records",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_exemption_rules_expense_entries_LedgerId_TargetEntryId",
                table: "exemption_rules",
                columns: new[] { "LedgerId", "TargetEntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_entries_expense_entries_LedgerId_CorrectionOfEntryId",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CorrectionOfEntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_entries_ledger_memberships_LedgerId_CreatorMembershi~",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CreatorMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_payments_expense_entries_LedgerId_EntryId",
                table: "expense_payments",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_payments_ledger_memberships_LedgerId_PayerMembership~",
                table: "expense_payments",
                columns: new[] { "LedgerId", "PayerMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_split_plans_expense_entries_LedgerId_EntryId",
                table: "expense_split_plans",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_invitations_ledger_memberships_LedgerId_InvitedByMemb~",
                table: "ledger_invitations",
                columns: new[] { "LedgerId", "InvitedByMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_FromM~",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "FromMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_ToMem~",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "ToMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_expense_entries_LedgerId_EntryId",
                table: "notifications",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_lines_ledger_memberships_LedgerId_MembershipId",
                table: "settlement_lines",
                columns: new[] { "LedgerId", "MembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_lines_settlement_reports_LedgerId_ReportId",
                table: "settlement_lines",
                columns: new[] { "LedgerId", "ReportId" },
                principalTable: "settlement_reports",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_report_entries_expense_entries_LedgerId_EntryId",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "EntryId" },
                principalTable: "expense_entries",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_report_entries_settlement_reports_LedgerId_Report~",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "ReportId" },
                principalTable: "settlement_reports",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_reports_ledger_memberships_LedgerId_GeneratedByMe~",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "GeneratedByMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_LedgerId_CreditorMem~",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "CreditorMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_LedgerId_DebtorMembe~",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "DebtorMembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_settlement_reports_LedgerId_ReportId",
                table: "settlement_transfers",
                columns: new[] { "LedgerId", "ReportId" },
                principalTable: "settlement_reports",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_split_shares_expense_split_plans_LedgerId_SplitPlanId",
                table: "split_shares",
                columns: new[] { "LedgerId", "SplitPlanId" },
                principalTable: "expense_split_plans",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_split_shares_ledger_memberships_LedgerId_MembershipId",
                table: "split_shares",
                columns: new[] { "LedgerId", "MembershipId" },
                principalTable: "ledger_memberships",
                principalColumns: new[] { "LedgerId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_expense_entries_LedgerId_EntryId",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_ApplicantMembe~",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_ReviewerMember~",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_approval_requests_ledger_memberships_LedgerId_TargetMembersh~",
                table: "approval_requests");

            migrationBuilder.DropForeignKey(
                name: "FK_change_records_expense_entries_LedgerId_EntryId",
                table: "change_records");

            migrationBuilder.DropForeignKey(
                name: "FK_exemption_rules_expense_entries_LedgerId_TargetEntryId",
                table: "exemption_rules");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_entries_expense_entries_LedgerId_CorrectionOfEntryId",
                table: "expense_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_entries_ledger_memberships_LedgerId_CreatorMembershi~",
                table: "expense_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_payments_expense_entries_LedgerId_EntryId",
                table: "expense_payments");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_payments_ledger_memberships_LedgerId_PayerMembership~",
                table: "expense_payments");

            migrationBuilder.DropForeignKey(
                name: "FK_expense_split_plans_expense_entries_LedgerId_EntryId",
                table: "expense_split_plans");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_invitations_ledger_memberships_LedgerId_InvitedByMemb~",
                table: "ledger_invitations");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_FromM~",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_ToMem~",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_notifications_expense_entries_LedgerId_EntryId",
                table: "notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_lines_ledger_memberships_LedgerId_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_lines_settlement_reports_LedgerId_ReportId",
                table: "settlement_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_report_entries_expense_entries_LedgerId_EntryId",
                table: "settlement_report_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_report_entries_settlement_reports_LedgerId_Report~",
                table: "settlement_report_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_reports_ledger_memberships_LedgerId_GeneratedByMe~",
                table: "settlement_reports");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_LedgerId_CreditorMem~",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_LedgerId_DebtorMembe~",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_settlement_transfers_settlement_reports_LedgerId_ReportId",
                table: "settlement_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_split_shares_expense_split_plans_LedgerId_SplitPlanId",
                table: "split_shares");

            migrationBuilder.DropForeignKey(
                name: "FK_split_shares_ledger_memberships_LedgerId_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_split_shares_LedgerId_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_split_shares_LedgerId_SplitPlanId_MembershipId",
                table: "split_shares");

            migrationBuilder.DropIndex(
                name: "IX_settlement_transfers_LedgerId_CreditorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropIndex(
                name: "IX_settlement_transfers_LedgerId_DebtorMembershipId",
                table: "settlement_transfers");

            migrationBuilder.DropIndex(
                name: "UX_settlement_transfers_report_parties",
                table: "settlement_transfers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_settlement_reports_LedgerId_Id",
                table: "settlement_reports");

            migrationBuilder.DropIndex(
                name: "IX_settlement_reports_LedgerId_GeneratedByMembershipId",
                table: "settlement_reports");

            migrationBuilder.DropIndex(
                name: "IX_settlement_report_entries_LedgerId_EntryId",
                table: "settlement_report_entries");

            migrationBuilder.DropIndex(
                name: "IX_settlement_report_entries_LedgerId_ReportId",
                table: "settlement_report_entries");

            migrationBuilder.DropIndex(
                name: "IX_settlement_lines_LedgerId_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropIndex(
                name: "IX_settlement_lines_LedgerId_ReportId_MembershipId",
                table: "settlement_lines");

            migrationBuilder.DropIndex(
                name: "IX_notifications_LedgerId_EntryId",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_FromMembershipId",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_ToMembershipId",
                table: "ledger_ownership_transfers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ledger_memberships_LedgerId_Id",
                table: "ledger_memberships");

            migrationBuilder.DropIndex(
                name: "IX_ledger_invitations_LedgerId_InvitedByMembershipId",
                table: "ledger_invitations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_expense_split_plans_LedgerId_Id",
                table: "expense_split_plans");

            migrationBuilder.DropIndex(
                name: "IX_expense_split_plans_LedgerId_EntryId",
                table: "expense_split_plans");

            migrationBuilder.DropIndex(
                name: "IX_expense_payments_LedgerId_EntryId_PayerMembershipId",
                table: "expense_payments");

            migrationBuilder.DropIndex(
                name: "IX_expense_payments_LedgerId_PayerMembershipId",
                table: "expense_payments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_expense_entries_LedgerId_Id",
                table: "expense_entries");

            migrationBuilder.DropIndex(
                name: "IX_expense_entries_LedgerId_CorrectionOfEntryId",
                table: "expense_entries");

            migrationBuilder.DropIndex(
                name: "IX_expense_entries_LedgerId_CreatorMembershipId",
                table: "expense_entries");

            migrationBuilder.DropIndex(
                name: "IX_exemption_rules_LedgerId_TargetEntryId_TargetAction",
                table: "exemption_rules");

            migrationBuilder.DropIndex(
                name: "IX_change_records_LedgerId_EntryId_ChangeNo",
                table: "change_records");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_LedgerId_ApplicantMembershipId",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_LedgerId_EntryId_Status",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_LedgerId_ReviewerMembershipId",
                table: "approval_requests");

            migrationBuilder.DropIndex(
                name: "IX_approval_requests_LedgerId_TargetMembershipId_Status",
                table: "approval_requests");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "split_shares");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "settlement_transfers");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "settlement_report_entries");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "settlement_lines");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "expense_split_plans");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "expense_payments");

            migrationBuilder.DropColumn(
                name: "LedgerId",
                table: "change_records");

            migrationBuilder.CreateIndex(
                name: "IX_split_shares_MembershipId",
                table: "split_shares",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_split_shares_SplitPlanId_MembershipId",
                table: "split_shares",
                columns: new[] { "SplitPlanId", "MembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_transfers_CreditorMembershipId",
                table: "settlement_transfers",
                column: "CreditorMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_transfers_DebtorMembershipId",
                table: "settlement_transfers",
                column: "DebtorMembershipId");

            migrationBuilder.CreateIndex(
                name: "UX_settlement_transfers_report_parties",
                table: "settlement_transfers",
                columns: new[] { "ReportId", "DebtorMembershipId", "CreditorMembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_reports_GeneratedByMembershipId",
                table: "settlement_reports",
                column: "GeneratedByMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_ReportId",
                table: "settlement_report_entries",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_lines_MembershipId",
                table: "settlement_lines",
                column: "MembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_settlement_lines_ReportId_MembershipId",
                table: "settlement_lines",
                columns: new[] { "ReportId", "MembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_EntryId",
                table: "notifications",
                column: "EntryId");

            migrationBuilder.CreateIndex(
                name: "IX_notifications_LedgerId",
                table: "notifications",
                column: "LedgerId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_FromMembershipId",
                table: "ledger_ownership_transfers",
                column: "FromMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_ToMembershipId",
                table: "ledger_ownership_transfers",
                column: "ToMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_invitations_InvitedByMembershipId",
                table: "ledger_invitations",
                column: "InvitedByMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_expense_payments_EntryId_PayerMembershipId",
                table: "expense_payments",
                columns: new[] { "EntryId", "PayerMembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expense_payments_PayerMembershipId",
                table: "expense_payments",
                column: "PayerMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_CorrectionOfEntryId",
                table: "expense_entries",
                column: "CorrectionOfEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_CreatorMembershipId",
                table: "expense_entries",
                column: "CreatorMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_exemption_rules_TargetEntryId_TargetAction",
                table: "exemption_rules",
                columns: new[] { "TargetEntryId", "TargetAction" });

            migrationBuilder.CreateIndex(
                name: "IX_change_records_EntryId_ChangeNo",
                table: "change_records",
                columns: new[] { "EntryId", "ChangeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_ApplicantMembershipId",
                table: "approval_requests",
                column: "ApplicantMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_EntryId_Status",
                table: "approval_requests",
                columns: new[] { "EntryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_ReviewerMembershipId",
                table: "approval_requests",
                column: "ReviewerMembershipId");

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_TargetMembershipId_Status",
                table: "approval_requests",
                columns: new[] { "TargetMembershipId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_expense_entries_EntryId",
                table: "approval_requests",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_ApplicantMembershipId",
                table: "approval_requests",
                column: "ApplicantMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_ReviewerMembershipId",
                table: "approval_requests",
                column: "ReviewerMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_approval_requests_ledger_memberships_TargetMembershipId",
                table: "approval_requests",
                column: "TargetMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_change_records_expense_entries_EntryId",
                table: "change_records",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_exemption_rules_expense_entries_TargetEntryId",
                table: "exemption_rules",
                column: "TargetEntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_entries_expense_entries_CorrectionOfEntryId",
                table: "expense_entries",
                column: "CorrectionOfEntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_entries_ledger_memberships_CreatorMembershipId",
                table: "expense_entries",
                column: "CreatorMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_payments_expense_entries_EntryId",
                table: "expense_payments",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_payments_ledger_memberships_PayerMembershipId",
                table: "expense_payments",
                column: "PayerMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_expense_split_plans_expense_entries_EntryId",
                table: "expense_split_plans",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_invitations_ledger_memberships_InvitedByMembershipId",
                table: "ledger_invitations",
                column: "InvitedByMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_FromMembership~",
                table: "ledger_ownership_transfers",
                column: "FromMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ledger_ownership_transfers_ledger_memberships_ToMembershipId",
                table: "ledger_ownership_transfers",
                column: "ToMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_notifications_expense_entries_EntryId",
                table: "notifications",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_lines_ledger_memberships_MembershipId",
                table: "settlement_lines",
                column: "MembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_lines_settlement_reports_ReportId",
                table: "settlement_lines",
                column: "ReportId",
                principalTable: "settlement_reports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_report_entries_expense_entries_EntryId",
                table: "settlement_report_entries",
                column: "EntryId",
                principalTable: "expense_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_report_entries_settlement_reports_ReportId",
                table: "settlement_report_entries",
                column: "ReportId",
                principalTable: "settlement_reports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_reports_ledger_memberships_GeneratedByMembershipId",
                table: "settlement_reports",
                column: "GeneratedByMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_CreditorMembershipId",
                table: "settlement_transfers",
                column: "CreditorMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_ledger_memberships_DebtorMembershipId",
                table: "settlement_transfers",
                column: "DebtorMembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_settlement_transfers_settlement_reports_ReportId",
                table: "settlement_transfers",
                column: "ReportId",
                principalTable: "settlement_reports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_split_shares_expense_split_plans_SplitPlanId",
                table: "split_shares",
                column: "SplitPlanId",
                principalTable: "expense_split_plans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_split_shares_ledger_memberships_MembershipId",
                table: "split_shares",
                column: "MembershipId",
                principalTable: "ledger_memberships",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
