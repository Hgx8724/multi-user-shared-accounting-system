using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseSplit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialMySqlSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledger_purge_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerIdSnapshot = table.Column<Guid>(type: "char(36)", nullable: false),
                    PurgedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    PurgedBy = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    RequestId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    RetentionPolicyVersion = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    DeletedRowCounts = table.Column<string>(type: "json", nullable: false),
                    Result = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_purge_records", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Username = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    NormalizedUsername = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    FailedLoginCount = table.Column<int>(type: "int", nullable: false),
                    LockoutEndUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeletionRequestedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    ActiveNormalizedUsername = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true, computedColumnSql: "CASE WHEN `Status` <> 'Closed' THEN `NormalizedUsername` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_accounts", x => x.Id);
                    table.CheckConstraint("CK_user_accounts_closed_times", "`Status` <> 'Closed' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `ClosedAtUtc` IS NOT NULL)");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "account_lifecycle_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    EventType = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RequestId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Result = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Details = table.Column<string>(type: "json", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_lifecycle_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_account_lifecycle_events_user_accounts_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_account_lifecycle_events_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "auth_bindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AuthType = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    ProviderKey = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    ExternalSubject = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    SecretHash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    Status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    BoundAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    UnboundAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    UnboundByUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    LastUsedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    MetadataJson = table.Column<string>(type: "json", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    ActiveAuthType = table.Column<string>(type: "varchar(255)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `AuthType` ELSE NULL END", stored: true),
                    ActiveExternalSubject = table.Column<string>(type: "varchar(255)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `ExternalSubject` ELSE NULL END", stored: true),
                    ActiveProviderKey = table.Column<string>(type: "varchar(255)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `ProviderKey` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_bindings", x => x.Id);
                    table.CheckConstraint("CK_auth_bindings_active_verified", "`Status` <> 'Active' OR `VerifiedAtUtc` IS NOT NULL");
                    table.CheckConstraint("CK_auth_bindings_password_secret", "`AuthType` <> 'Password' OR `SecretHash` IS NOT NULL");
                    table.CheckConstraint("CK_auth_bindings_revoked_time", "`Status` <> 'Revoked' OR `UnboundAtUtc` IS NOT NULL");
                    table.CheckConstraint("CK_auth_bindings_unbound_after_bound", "`UnboundAtUtc` IS NULL OR `UnboundAtUtc` >= `BoundAtUtc`");
                    table.ForeignKey(
                        name: "FK_auth_bindings_user_accounts_UnboundByUserId",
                        column: x => x.UnboundByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auth_bindings_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledgers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Status = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: false),
                    RoundingCursor = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeletionRequestedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeletionRequestedByUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    DeletionScheduledAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    DeletionReason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    RetentionUntilUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledgers", x => x.Id);
                    table.CheckConstraint("CK_ledgers_deleted_fields", "`Status` <> 'Deleted' OR (`DeletedAtUtc` IS NOT NULL AND `DeletedByUserId` IS NOT NULL AND `RetentionUntilUtc` IS NOT NULL)");
                    table.CheckConstraint("CK_ledgers_pending_deletion_fields", "`Status` <> 'PendingDeletion' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `DeletionRequestedByUserId` IS NOT NULL AND `DeletionScheduledAtUtc` IS NOT NULL)");
                    table.CheckConstraint("CK_ledgers_retention_after_deletion", "`DeletedAtUtc` IS NULL OR `RetentionUntilUtc` IS NULL OR `RetentionUntilUtc` > `DeletedAtUtc`");
                    table.ForeignKey(
                        name: "FK_ledgers_user_accounts_DeletedByUserId",
                        column: x => x.DeletedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledgers_user_accounts_DeletionRequestedByUserId",
                        column: x => x.DeletionRequestedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ledgers_user_accounts_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "auth_security_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    AuthBindingId = table.Column<Guid>(type: "char(36)", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    EventType = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RequestId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Result = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    FailureReason = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true),
                    PrincipalHash = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true),
                    IpAddress = table.Column<string>(type: "varchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "varchar(512)", maxLength: 512, nullable: true),
                    MetadataJson = table.Column<string>(type: "json", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_security_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_auth_security_events_auth_bindings_AuthBindingId",
                        column: x => x.AuthBindingId,
                        principalTable: "auth_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auth_security_events_user_accounts_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auth_security_events_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "auth_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AuthBindingId = table.Column<Guid>(type: "char(36)", nullable: true),
                    SessionTokenHash = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CreatedByIp = table.Column<string>(type: "varchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "varchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_auth_sessions_auth_bindings_AuthBindingId",
                        column: x => x.AuthBindingId,
                        principalTable: "auth_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auth_sessions_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Action = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    TargetType = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    TargetId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Result = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    RequestId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    Details = table.Column<string>(type: "json", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_audit_logs_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_audit_logs_user_accounts_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledger_deletion_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ExecuteAfterUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ExecutedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    CancellationIdempotencyKey = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    PendingLedgerId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_deletion_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ledger_deletion_requests_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_deletion_requests_user_accounts_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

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
                name: "ledger_memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Role = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Remark = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    JoinedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LeftAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ActiveUserId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Active' THEN `UserId` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_memberships", x => x.Id);
                    table.UniqueConstraint("AK_ledger_memberships_LedgerId_Id", x => new { x.LedgerId, x.Id });
                    table.CheckConstraint("CK_ledger_memberships_active_period", "`Status` <> 'Active' OR `LeftAtUtc` IS NULL");
                    table.CheckConstraint("CK_ledger_memberships_inactive_period", "`Status` <> 'Inactive' OR `LeftAtUtc` IS NOT NULL");
                    table.CheckConstraint("CK_ledger_memberships_period_order", "`LeftAtUtc` IS NULL OR `LeftAtUtc` >= `JoinedAtUtc`");
                    table.ForeignKey(
                        name: "FK_ledger_memberships_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_memberships_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "rounding_allocation_states",
                columns: table => new
                {
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Numerator = table.Column<string>(type: "longtext", nullable: false),
                    Denominator = table.Column<string>(type: "longtext", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rounding_allocation_states", x => new { x.LedgerId, x.UserId });
                    table.ForeignKey(
                        name: "FK_rounding_allocation_states_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_rounding_allocation_states_user_accounts_UserId",
                        column: x => x.UserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "expense_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreatorMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Purpose = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Category = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    Remark = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LastModifiedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    CorrectionOfEntryId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expense_entries", x => x.Id);
                    table.UniqueConstraint("AK_expense_entries_LedgerId_Id", x => new { x.LedgerId, x.Id });
                    table.CheckConstraint("CK_expense_entries_amount_min", "`Amount` >= 0.01");
                    table.ForeignKey(
                        name: "FK_expense_entries_expense_entries_LedgerId_CorrectionOfEntryId",
                        columns: x => new { x.LedgerId, x.CorrectionOfEntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_expense_entries_ledger_memberships_LedgerId_CreatorMembershi~",
                        columns: x => new { x.LedgerId, x.CreatorMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_expense_entries_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ledger_invitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    InvitedByMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    InviteCodeHash = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    Role = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger_invitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ledger_invitations_ledger_memberships_LedgerId_InvitedByMemb~",
                        columns: x => new { x.LedgerId, x.InvitedByMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_invitations_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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
                        name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_FromM~",
                        columns: x => new { x.LedgerId, x.FromMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_ownership_transfers_ledger_memberships_LedgerId_ToMem~",
                        columns: x => new { x.LedgerId, x.ToMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ledger_ownership_transfers_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "settlement_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    GeneratedByMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    TotalAmountCents = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_reports", x => x.Id);
                    table.UniqueConstraint("AK_settlement_reports_LedgerId_Id", x => new { x.LedgerId, x.Id });
                    table.ForeignKey(
                        name: "FK_settlement_reports_ledger_memberships_LedgerId_GeneratedByMe~",
                        columns: x => new { x.LedgerId, x.GeneratedByMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_reports_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "approval_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: true),
                    TargetMembershipId = table.Column<Guid>(type: "char(36)", nullable: true),
                    ApplicantMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    RequestType = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    PayloadSnapshot = table.Column<string>(type: "json", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ReviewerMembershipId = table.Column<Guid>(type: "char(36)", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ReviewRemark = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PendingEntryId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Pending' THEN `EntryId` ELSE NULL END", stored: true),
                    PendingMembershipId = table.Column<Guid>(type: "char(36)", nullable: true, computedColumnSql: "CASE WHEN `Status` = 'Pending' AND `RequestType` = 'ChangeMemberRemark' THEN `TargetMembershipId` ELSE NULL END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_requests", x => x.Id);
                    table.CheckConstraint("CK_approval_requests_target", "(`RequestType` = 'ChangeMemberRemark' AND `EntryId` IS NULL AND `TargetMembershipId` IS NOT NULL) OR (`RequestType` IN ('CreateEntry', 'UpdateEntry') AND `EntryId` IS NOT NULL AND `TargetMembershipId` IS NULL)");
                    table.ForeignKey(
                        name: "FK_approval_requests_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_approval_requests_ledger_memberships_LedgerId_ApplicantMembe~",
                        columns: x => new { x.LedgerId, x.ApplicantMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_approval_requests_ledger_memberships_LedgerId_ReviewerMember~",
                        columns: x => new { x.LedgerId, x.ReviewerMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_approval_requests_ledger_memberships_LedgerId_TargetMembersh~",
                        columns: x => new { x.LedgerId, x.TargetMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_approval_requests_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "change_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ChangeNo = table.Column<long>(type: "bigint", nullable: false),
                    OperatorUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    BeforeSnapshot = table.Column<string>(type: "json", nullable: false),
                    AfterSnapshot = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_change_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_change_records_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_change_records_user_accounts_OperatorUserId",
                        column: x => x.OperatorUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "exemption_rules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TargetEntryId = table.Column<Guid>(type: "char(36)", nullable: true),
                    TargetField = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    TargetAction = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    Enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exemption_rules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_exemption_rules_expense_entries_LedgerId_TargetEntryId",
                        columns: x => new { x.LedgerId, x.TargetEntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_exemption_rules_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_exemption_rules_user_accounts_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "expense_payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: false),
                    PayerMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(20,2)", precision: 20, scale: 2, nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expense_payments", x => x.Id);
                    table.CheckConstraint("CK_expense_payments_amount_positive", "`Amount` > 0");
                    table.ForeignKey(
                        name: "FK_expense_payments_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_expense_payments_ledger_memberships_LedgerId_PayerMembership~",
                        columns: x => new { x.LedgerId, x.PayerMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "expense_split_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: false),
                    StrategyType = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    ParticipantCount = table.Column<int>(type: "int", nullable: false),
                    TotalCents = table.Column<long>(type: "bigint", nullable: false),
                    RoundingCursorBefore = table.Column<long>(type: "bigint", nullable: false),
                    RoundingCursorAfter = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expense_split_plans", x => x.Id);
                    table.UniqueConstraint("AK_expense_split_plans_LedgerId_Id", x => new { x.LedgerId, x.Id });
                    table.CheckConstraint("CK_expense_split_plans_participants", "`ParticipantCount` > 0");
                    table.ForeignKey(
                        name: "FK_expense_split_plans_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EntryId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    Content = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ReadAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_notifications_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_notifications_ledgers_LedgerId",
                        column: x => x.LedgerId,
                        principalTable: "ledgers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_notifications_user_accounts_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalTable: "user_accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "settlement_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReportId = table.Column<Guid>(type: "char(36)", nullable: false),
                    MembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DisplayName = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    ShareTotalCents = table.Column<long>(type: "bigint", nullable: false),
                    NetAmountCents = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_settlement_lines_ledger_memberships_LedgerId_MembershipId",
                        columns: x => new { x.LedgerId, x.MembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_lines_settlement_reports_LedgerId_ReportId",
                        columns: x => new { x.LedgerId, x.ReportId },
                        principalTable: "settlement_reports",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "settlement_report_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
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
                        name: "FK_settlement_report_entries_expense_entries_LedgerId_EntryId",
                        columns: x => new { x.LedgerId, x.EntryId },
                        principalTable: "expense_entries",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_report_entries_settlement_reports_LedgerId_Report~",
                        columns: x => new { x.LedgerId, x.ReportId },
                        principalTable: "settlement_reports",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "settlement_transfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReportId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DebtorMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreditorMembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AmountCents = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settlement_transfers", x => x.Id);
                    table.CheckConstraint("CK_settlement_transfers_amount_positive", "`AmountCents` > 0");
                    table.ForeignKey(
                        name: "FK_settlement_transfers_ledger_memberships_LedgerId_CreditorMem~",
                        columns: x => new { x.LedgerId, x.CreditorMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_transfers_ledger_memberships_LedgerId_DebtorMembe~",
                        columns: x => new { x.LedgerId, x.DebtorMembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_settlement_transfers_settlement_reports_LedgerId_ReportId",
                        columns: x => new { x.LedgerId, x.ReportId },
                        principalTable: "settlement_reports",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "split_shares",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    LedgerId = table.Column<Guid>(type: "char(36)", nullable: false),
                    SplitPlanId = table.Column<Guid>(type: "char(36)", nullable: false),
                    MembershipId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AmountCents = table.Column<long>(type: "bigint", nullable: false),
                    RoundingAdjustmentCents = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_split_shares", x => x.Id);
                    table.CheckConstraint("CK_split_shares_amount_nonnegative", "`AmountCents` >= 0");
                    table.ForeignKey(
                        name: "FK_split_shares_expense_split_plans_LedgerId_SplitPlanId",
                        columns: x => new { x.LedgerId, x.SplitPlanId },
                        principalTable: "expense_split_plans",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_split_shares_ledger_memberships_LedgerId_MembershipId",
                        columns: x => new { x.LedgerId, x.MembershipId },
                        principalTable: "ledger_memberships",
                        principalColumns: new[] { "LedgerId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_account_lifecycle_events_ActorUserId_OccurredAtUtc",
                table: "account_lifecycle_events",
                columns: new[] { "ActorUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_account_lifecycle_events_UserId_OccurredAtUtc",
                table: "account_lifecycle_events",
                columns: new[] { "UserId", "OccurredAtUtc" });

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
                name: "IX_approval_requests_LedgerId_Status",
                table: "approval_requests",
                columns: new[] { "LedgerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_LedgerId_TargetMembershipId_Status",
                table: "approval_requests",
                columns: new[] { "LedgerId", "TargetMembershipId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_approval_requests_pending_entry",
                table: "approval_requests",
                column: "PendingEntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_approval_requests_pending_membership",
                table: "approval_requests",
                column: "PendingMembershipId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_ActorUserId_CreatedAtUtc",
                table: "audit_logs",
                columns: new[] { "ActorUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_LedgerId_CreatedAtUtc",
                table: "audit_logs",
                columns: new[] { "LedgerId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_TargetType_TargetId",
                table: "audit_logs",
                columns: new[] { "TargetType", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_bindings_LastUsedAtUtc",
                table: "auth_bindings",
                column: "LastUsedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_auth_bindings_UnboundByUserId",
                table: "auth_bindings",
                column: "UnboundByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_auth_bindings_UserId",
                table: "auth_bindings",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_auth_bindings_UserId_Status",
                table: "auth_bindings",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_auth_bindings_active_identity",
                table: "auth_bindings",
                columns: new[] { "ActiveAuthType", "ActiveProviderKey", "ActiveExternalSubject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_auth_security_events_ActorUserId_OccurredAtUtc",
                table: "auth_security_events",
                columns: new[] { "ActorUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_security_events_AuthBindingId_OccurredAtUtc",
                table: "auth_security_events",
                columns: new[] { "AuthBindingId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_security_events_UserId_OccurredAtUtc",
                table: "auth_security_events",
                columns: new[] { "UserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_sessions_AuthBindingId",
                table: "auth_sessions",
                column: "AuthBindingId");

            migrationBuilder.CreateIndex(
                name: "IX_auth_sessions_SessionTokenHash",
                table: "auth_sessions",
                column: "SessionTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_auth_sessions_UserId_ExpiresAtUtc",
                table: "auth_sessions",
                columns: new[] { "UserId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_change_records_LedgerId_EntryId_ChangeNo",
                table: "change_records",
                columns: new[] { "LedgerId", "EntryId", "ChangeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_change_records_OperatorUserId",
                table: "change_records",
                column: "OperatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_exemption_rules_CreatedByUserId",
                table: "exemption_rules",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_exemption_rules_LedgerId_Enabled",
                table: "exemption_rules",
                columns: new[] { "LedgerId", "Enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_exemption_rules_LedgerId_TargetEntryId_TargetAction",
                table: "exemption_rules",
                columns: new[] { "LedgerId", "TargetEntryId", "TargetAction" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_CorrectionOfEntryId",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CorrectionOfEntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_CreatorMembershipId",
                table: "expense_entries",
                columns: new[] { "LedgerId", "CreatorMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_OccurredAtUtc",
                table: "expense_entries",
                columns: new[] { "LedgerId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_expense_entries_LedgerId_Status",
                table: "expense_entries",
                columns: new[] { "LedgerId", "Status" });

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
                name: "IX_expense_split_plans_EntryId",
                table: "expense_split_plans",
                column: "EntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expense_split_plans_LedgerId_EntryId",
                table: "expense_split_plans",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_deletion_requests_LedgerId_Status",
                table: "ledger_deletion_requests",
                columns: new[] { "LedgerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_deletion_requests_RequestedByUserId",
                table: "ledger_deletion_requests",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_ledger_deletion_requests_cancellation_idempotency",
                table: "ledger_deletion_requests",
                columns: new[] { "LedgerId", "RequestedByUserId", "CancellationIdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ledger_deletion_requests_idempotency",
                table: "ledger_deletion_requests",
                columns: new[] { "LedgerId", "RequestedByUserId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ledger_deletion_requests_pending",
                table: "ledger_deletion_requests",
                column: "PendingLedgerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_invitations_InviteCodeHash",
                table: "ledger_invitations",
                column: "InviteCodeHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_invitations_LedgerId_ExpiresAtUtc",
                table: "ledger_invitations",
                columns: new[] { "LedgerId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_invitations_LedgerId_InvitedByMembershipId",
                table: "ledger_invitations",
                columns: new[] { "LedgerId", "InvitedByMembershipId" });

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
                name: "IX_ledger_memberships_LedgerId_UserId_JoinedAtUtc",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "UserId", "JoinedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_memberships_UserId",
                table: "ledger_memberships",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_ledger_memberships_active_user",
                table: "ledger_memberships",
                columns: new[] { "LedgerId", "ActiveUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_FromMembershipId",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "FromMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_Status",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_ownership_transfers_LedgerId_ToMembershipId",
                table: "ledger_ownership_transfers",
                columns: new[] { "LedgerId", "ToMembershipId" });

            migrationBuilder.CreateIndex(
                name: "UX_ledger_ownership_transfers_pending",
                table: "ledger_ownership_transfers",
                column: "PendingLedgerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_purge_records_LedgerIdSnapshot_PurgedAtUtc",
                table: "ledger_purge_records",
                columns: new[] { "LedgerIdSnapshot", "PurgedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_purge_records_RequestId",
                table: "ledger_purge_records",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledgers_DeletedByUserId",
                table: "ledgers",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ledgers_DeletionRequestedByUserId",
                table: "ledgers",
                column: "DeletionRequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ledgers_OwnerUserId",
                table: "ledgers",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ledgers_RetentionUntilUtc",
                table: "ledgers",
                column: "RetentionUntilUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ledgers_Status",
                table: "ledgers",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_notifications_LedgerId_EntryId",
                table: "notifications",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_notifications_RecipientUserId_ReadAtUtc_CreatedAtUtc",
                table: "notifications",
                columns: new[] { "RecipientUserId", "ReadAtUtc", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_rounding_allocation_states_UserId",
                table: "rounding_allocation_states",
                column: "UserId");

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
                name: "IX_settlement_report_entries_EntryId",
                table: "settlement_report_entries",
                column: "EntryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_LedgerId_EntryId",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_report_entries_LedgerId_ReportId",
                table: "settlement_report_entries",
                columns: new[] { "LedgerId", "ReportId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_reports_LedgerId_GeneratedAtUtc",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "GeneratedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_reports_LedgerId_GeneratedByMembershipId",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "GeneratedByMembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_settlement_reports_LedgerId_IdempotencyKey",
                table: "settlement_reports",
                columns: new[] { "LedgerId", "IdempotencyKey" },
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
                name: "IX_split_shares_LedgerId_MembershipId",
                table: "split_shares",
                columns: new[] { "LedgerId", "MembershipId" });

            migrationBuilder.CreateIndex(
                name: "IX_split_shares_LedgerId_SplitPlanId_MembershipId",
                table: "split_shares",
                columns: new[] { "LedgerId", "SplitPlanId", "MembershipId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_accounts_DeletionRequestedAtUtc",
                table: "user_accounts",
                column: "DeletionRequestedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_user_accounts_Status",
                table: "user_accounts",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_user_accounts_active_normalized_username",
                table: "user_accounts",
                column: "ActiveNormalizedUsername",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_lifecycle_events");

            migrationBuilder.DropTable(
                name: "approval_requests");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "auth_security_events");

            migrationBuilder.DropTable(
                name: "auth_sessions");

            migrationBuilder.DropTable(
                name: "change_records");

            migrationBuilder.DropTable(
                name: "exemption_rules");

            migrationBuilder.DropTable(
                name: "expense_payments");

            migrationBuilder.DropTable(
                name: "ledger_deletion_requests");

            migrationBuilder.DropTable(
                name: "ledger_invitations");

            migrationBuilder.DropTable(
                name: "ledger_lifecycle_holds");

            migrationBuilder.DropTable(
                name: "ledger_ownership_transfers");

            migrationBuilder.DropTable(
                name: "ledger_purge_records");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "rounding_allocation_states");

            migrationBuilder.DropTable(
                name: "settlement_lines");

            migrationBuilder.DropTable(
                name: "settlement_report_entries");

            migrationBuilder.DropTable(
                name: "settlement_transfers");

            migrationBuilder.DropTable(
                name: "split_shares");

            migrationBuilder.DropTable(
                name: "auth_bindings");

            migrationBuilder.DropTable(
                name: "settlement_reports");

            migrationBuilder.DropTable(
                name: "expense_split_plans");

            migrationBuilder.DropTable(
                name: "expense_entries");

            migrationBuilder.DropTable(
                name: "ledger_memberships");

            migrationBuilder.DropTable(
                name: "ledgers");

            migrationBuilder.DropTable(
                name: "user_accounts");
        }
    }
}
