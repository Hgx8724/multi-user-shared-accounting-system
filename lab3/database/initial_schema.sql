CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
CREATE TABLE `ledger_purge_records` (
    `Id` char(36) NOT NULL,
    `LedgerIdSnapshot` char(36) NOT NULL,
    `PurgedAtUtc` datetime(6) NOT NULL,
    `PurgedBy` varchar(128) NOT NULL,
    `RequestId` varchar(64) NOT NULL,
    `RetentionPolicyVersion` varchar(64) NOT NULL,
    `DeletedRowCounts` json NOT NULL,
    `Result` varchar(32) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `user_accounts` (
    `Id` char(36) NOT NULL,
    `Username` varchar(32) NOT NULL,
    `NormalizedUsername` varchar(32) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `FailedLoginCount` int NOT NULL,
    `LockoutEndUtc` datetime(6) NULL,
    `DeletionRequestedAtUtc` datetime(6) NULL,
    `ClosedAtUtc` datetime(6) NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `Version` bigint NOT NULL,
    `ActiveNormalizedUsername` varchar(32) AS (CASE WHEN `Status` <> 'Closed' THEN `NormalizedUsername` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_user_accounts_closed_times` CHECK (`Status` <> 'Closed' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `ClosedAtUtc` IS NOT NULL))
);

CREATE TABLE `account_lifecycle_events` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `ActorUserId` char(36) NULL,
    `EventType` varchar(32) NOT NULL,
    `OccurredAtUtc` datetime(6) NOT NULL,
    `RequestId` varchar(64) NOT NULL,
    `Result` varchar(16) NOT NULL,
    `Details` json NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_account_lifecycle_events_user_accounts_ActorUserId` FOREIGN KEY (`ActorUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_account_lifecycle_events_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `auth_bindings` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `AuthType` varchar(32) NOT NULL,
    `ProviderKey` varchar(64) NOT NULL,
    `ExternalSubject` varchar(255) NOT NULL,
    `SecretHash` varchar(255) NULL,
    `Status` varchar(32) NOT NULL,
    `BoundAtUtc` datetime(6) NOT NULL,
    `VerifiedAtUtc` datetime(6) NULL,
    `UnboundAtUtc` datetime(6) NULL,
    `UnboundByUserId` char(36) NULL,
    `LastUsedAtUtc` datetime(6) NULL,
    `MetadataJson` json NULL,
    `Version` bigint NOT NULL,
    `ActiveAuthType` varchar(255) AS (CASE WHEN `Status` = 'Active' THEN `AuthType` ELSE NULL END) NULL,
    `ActiveExternalSubject` varchar(255) AS (CASE WHEN `Status` = 'Active' THEN `ExternalSubject` ELSE NULL END) NULL,
    `ActiveProviderKey` varchar(255) AS (CASE WHEN `Status` = 'Active' THEN `ProviderKey` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_auth_bindings_active_verified` CHECK (`Status` <> 'Active' OR `VerifiedAtUtc` IS NOT NULL),
    CONSTRAINT `CK_auth_bindings_password_secret` CHECK (`AuthType` <> 'Password' OR `SecretHash` IS NOT NULL),
    CONSTRAINT `CK_auth_bindings_revoked_time` CHECK (`Status` <> 'Revoked' OR `UnboundAtUtc` IS NOT NULL),
    CONSTRAINT `CK_auth_bindings_unbound_after_bound` CHECK (`UnboundAtUtc` IS NULL OR `UnboundAtUtc` >= `BoundAtUtc`),
    CONSTRAINT `FK_auth_bindings_user_accounts_UnboundByUserId` FOREIGN KEY (`UnboundByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_auth_bindings_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `ledgers` (
    `Id` char(36) NOT NULL,
    `Name` varchar(100) NOT NULL,
    `OwnerUserId` char(36) NOT NULL,
    `Status` varchar(24) NOT NULL,
    `RoundingCursor` bigint NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `ArchivedAtUtc` datetime(6) NULL,
    `DeletionRequestedAtUtc` datetime(6) NULL,
    `DeletionRequestedByUserId` char(36) NULL,
    `DeletionScheduledAtUtc` datetime(6) NULL,
    `DeletedAtUtc` datetime(6) NULL,
    `DeletedByUserId` char(36) NULL,
    `DeletionReason` varchar(500) NULL,
    `RetentionUntilUtc` datetime(6) NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_ledgers_deleted_fields` CHECK (`Status` <> 'Deleted' OR (`DeletedAtUtc` IS NOT NULL AND `DeletedByUserId` IS NOT NULL AND `RetentionUntilUtc` IS NOT NULL)),
    CONSTRAINT `CK_ledgers_pending_deletion_fields` CHECK (`Status` <> 'PendingDeletion' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `DeletionRequestedByUserId` IS NOT NULL AND `DeletionScheduledAtUtc` IS NOT NULL)),
    CONSTRAINT `CK_ledgers_retention_after_deletion` CHECK (`DeletedAtUtc` IS NULL OR `RetentionUntilUtc` IS NULL OR `RetentionUntilUtc` > `DeletedAtUtc`),
    CONSTRAINT `FK_ledgers_user_accounts_DeletedByUserId` FOREIGN KEY (`DeletedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_ledgers_user_accounts_DeletionRequestedByUserId` FOREIGN KEY (`DeletionRequestedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_ledgers_user_accounts_OwnerUserId` FOREIGN KEY (`OwnerUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `auth_security_events` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NULL,
    `AuthBindingId` char(36) NULL,
    `ActorUserId` char(36) NULL,
    `EventType` varchar(32) NOT NULL,
    `OccurredAtUtc` datetime(6) NOT NULL,
    `RequestId` varchar(64) NOT NULL,
    `Result` varchar(16) NOT NULL,
    `FailureReason` varchar(128) NULL,
    `PrincipalHash` varchar(128) NULL,
    `IpAddress` varchar(45) NULL,
    `UserAgent` varchar(512) NULL,
    `MetadataJson` json NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_auth_security_events_auth_bindings_AuthBindingId` FOREIGN KEY (`AuthBindingId`) REFERENCES `auth_bindings` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_auth_security_events_user_accounts_ActorUserId` FOREIGN KEY (`ActorUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_auth_security_events_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `auth_sessions` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `AuthBindingId` char(36) NULL,
    `SessionTokenHash` varchar(128) NOT NULL,
    `ExpiresAtUtc` datetime(6) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `RevokedAtUtc` datetime(6) NULL,
    `CreatedByIp` varchar(45) NULL,
    `UserAgent` varchar(512) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_auth_sessions_auth_bindings_AuthBindingId` FOREIGN KEY (`AuthBindingId`) REFERENCES `auth_bindings` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_auth_sessions_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `audit_logs` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `ActorUserId` char(36) NULL,
    `Action` varchar(32) NOT NULL,
    `TargetType` varchar(64) NOT NULL,
    `TargetId` char(36) NULL,
    `Result` varchar(16) NOT NULL,
    `RequestId` varchar(64) NOT NULL,
    `Details` json NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_audit_logs_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_audit_logs_user_accounts_ActorUserId` FOREIGN KEY (`ActorUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `ledger_deletion_requests` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `RequestedByUserId` char(36) NOT NULL,
    `RequestedAtUtc` datetime(6) NOT NULL,
    `ExecuteAfterUtc` datetime(6) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Reason` varchar(500) NULL,
    `CancelledAtUtc` datetime(6) NULL,
    `ExecutedAtUtc` datetime(6) NULL,
    `Version` bigint NOT NULL,
    `IdempotencyKey` varchar(64) NULL,
    `CancellationIdempotencyKey` varchar(64) NULL,
    `PendingLedgerId` char(36) AS (CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ledger_deletion_requests_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_deletion_requests_user_accounts_RequestedByUserId` FOREIGN KEY (`RequestedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `ledger_lifecycle_holds` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `HoldType` varchar(32) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Reason` varchar(500) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `ExpiresAtUtc` datetime(6) NULL,
    `ReleasedAtUtc` datetime(6) NULL,
    `CreatedByUserId` char(36) NOT NULL,
    `ReleasedByUserId` char(36) NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_ledger_lifecycle_holds_active_release` CHECK (`Status` <> 'Active' OR (`ReleasedAtUtc` IS NULL AND `ReleasedByUserId` IS NULL)),
    CONSTRAINT `CK_ledger_lifecycle_holds_expiry_order` CHECK (`ExpiresAtUtc` IS NULL OR `ExpiresAtUtc` > `CreatedAtUtc`),
    CONSTRAINT `CK_ledger_lifecycle_holds_release_order` CHECK (`ReleasedAtUtc` IS NULL OR `ReleasedAtUtc` >= `CreatedAtUtc`),
    CONSTRAINT `CK_ledger_lifecycle_holds_released_fields` CHECK (`Status` <> 'Released' OR (`ReleasedAtUtc` IS NOT NULL AND `ReleasedByUserId` IS NOT NULL)),
    CONSTRAINT `FK_ledger_lifecycle_holds_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_lifecycle_holds_user_accounts_CreatedByUserId` FOREIGN KEY (`CreatedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_ledger_lifecycle_holds_user_accounts_ReleasedByUserId` FOREIGN KEY (`ReleasedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `ledger_memberships` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Role` varchar(16) NOT NULL,
    `Remark` varchar(500) NULL,
    `JoinedAtUtc` datetime(6) NOT NULL,
    `LeftAtUtc` datetime(6) NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `ActiveUserId` char(36) AS (CASE WHEN `Status` = 'Active' THEN `UserId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `AK_ledger_memberships_LedgerId_Id` UNIQUE (`LedgerId`, `Id`),
    CONSTRAINT `CK_ledger_memberships_active_period` CHECK (`Status` <> 'Active' OR `LeftAtUtc` IS NULL),
    CONSTRAINT `CK_ledger_memberships_inactive_period` CHECK (`Status` <> 'Inactive' OR `LeftAtUtc` IS NOT NULL),
    CONSTRAINT `CK_ledger_memberships_period_order` CHECK (`LeftAtUtc` IS NULL OR `LeftAtUtc` >= `JoinedAtUtc`),
    CONSTRAINT `FK_ledger_memberships_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_memberships_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `rounding_allocation_states` (
    `LedgerId` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Numerator` longtext NOT NULL,
    `Denominator` longtext NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`LedgerId`, `UserId`),
    CONSTRAINT `FK_rounding_allocation_states_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_rounding_allocation_states_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `expense_entries` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `CreatorMembershipId` char(36) NOT NULL,
    `Purpose` varchar(200) NOT NULL,
    `OccurredAtUtc` datetime(6) NOT NULL,
    `Category` varchar(32) NOT NULL,
    `Amount` decimal(20,2) NOT NULL,
    `Remark` varchar(500) NULL,
    `Status` varchar(16) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `LastModifiedAtUtc` datetime(6) NOT NULL,
    `CorrectionOfEntryId` char(36) NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `AK_expense_entries_LedgerId_Id` UNIQUE (`LedgerId`, `Id`),
    CONSTRAINT `CK_expense_entries_amount_min` CHECK (`Amount` >= 0.01),
    CONSTRAINT `FK_expense_entries_expense_entries_LedgerId_CorrectionOfEntryId` FOREIGN KEY (`LedgerId`, `CorrectionOfEntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_expense_entries_ledger_memberships_LedgerId_CreatorMembershi~` FOREIGN KEY (`LedgerId`, `CreatorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_expense_entries_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `ledger_invitations` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `InvitedByMembershipId` char(36) NOT NULL,
    `InviteCodeHash` varchar(128) NOT NULL,
    `Role` varchar(16) NOT NULL,
    `ExpiresAtUtc` datetime(6) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `AcceptedAtUtc` datetime(6) NULL,
    `RevokedAtUtc` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ledger_invitations_ledger_memberships_LedgerId_InvitedByMemb~` FOREIGN KEY (`LedgerId`, `InvitedByMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_invitations_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `ledger_ownership_transfers` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `FromMembershipId` char(36) NOT NULL,
    `ToMembershipId` char(36) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `RequestedAtUtc` datetime(6) NOT NULL,
    `ExpiresAtUtc` datetime(6) NOT NULL,
    `ResolvedAtUtc` datetime(6) NULL,
    `Version` bigint NOT NULL,
    `PendingLedgerId` char(36) AS (CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_ledger_ownership_transfers_distinct_members` CHECK (`FromMembershipId` <> `ToMembershipId`),
    CONSTRAINT `CK_ledger_ownership_transfers_expiry_order` CHECK (`ExpiresAtUtc` > `RequestedAtUtc`),
    CONSTRAINT `CK_ledger_ownership_transfers_resolved_state` CHECK ((`Status` = 'Pending' AND `ResolvedAtUtc` IS NULL) OR (`Status` <> 'Pending' AND `ResolvedAtUtc` IS NOT NULL)),
    CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_LedgerId_FromM~` FOREIGN KEY (`LedgerId`, `FromMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_LedgerId_ToMem~` FOREIGN KEY (`LedgerId`, `ToMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_ownership_transfers_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `settlement_reports` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `GeneratedByMembershipId` char(36) NOT NULL,
    `IdempotencyKey` varchar(64) NOT NULL,
    `GeneratedAtUtc` datetime(6) NOT NULL,
    `TotalAmountCents` bigint NOT NULL,
    `Status` varchar(16) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `AK_settlement_reports_LedgerId_Id` UNIQUE (`LedgerId`, `Id`),
    CONSTRAINT `FK_settlement_reports_ledger_memberships_LedgerId_GeneratedByMe~` FOREIGN KEY (`LedgerId`, `GeneratedByMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_reports_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `approval_requests` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `EntryId` char(36) NULL,
    `TargetMembershipId` char(36) NULL,
    `ApplicantMembershipId` char(36) NOT NULL,
    `RequestType` varchar(32) NOT NULL,
    `PayloadSnapshot` json NOT NULL,
    `Status` varchar(16) NOT NULL,
    `SubmittedAtUtc` datetime(6) NOT NULL,
    `ReviewerMembershipId` char(36) NULL,
    `ReviewedAtUtc` datetime(6) NULL,
    `ReviewRemark` varchar(500) NULL,
    `Version` bigint NOT NULL,
    `PendingEntryId` char(36) AS (CASE WHEN `Status` = 'Pending' THEN `EntryId` ELSE NULL END) NULL,
    `PendingMembershipId` char(36) AS (CASE WHEN `Status` = 'Pending' AND `RequestType` = 'ChangeMemberRemark' THEN `TargetMembershipId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_approval_requests_target` CHECK ((`RequestType` = 'ChangeMemberRemark' AND `EntryId` IS NULL AND `TargetMembershipId` IS NOT NULL) OR (`RequestType` IN ('CreateEntry', 'UpdateEntry') AND `EntryId` IS NOT NULL AND `TargetMembershipId` IS NULL)),
    CONSTRAINT `FK_approval_requests_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_ApplicantMembe~` FOREIGN KEY (`LedgerId`, `ApplicantMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_ReviewerMember~` FOREIGN KEY (`LedgerId`, `ReviewerMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_TargetMembersh~` FOREIGN KEY (`LedgerId`, `TargetMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `change_records` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `ChangeNo` bigint NOT NULL,
    `OperatorUserId` char(36) NOT NULL,
    `ChangedAtUtc` datetime(6) NOT NULL,
    `BeforeSnapshot` json NOT NULL,
    `AfterSnapshot` json NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_change_records_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_change_records_user_accounts_OperatorUserId` FOREIGN KEY (`OperatorUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `exemption_rules` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `TargetEntryId` char(36) NULL,
    `TargetField` varchar(64) NULL,
    `TargetAction` varchar(32) NOT NULL,
    `Enabled` tinyint(1) NOT NULL,
    `CreatedByUserId` char(36) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_exemption_rules_expense_entries_LedgerId_TargetEntryId` FOREIGN KEY (`LedgerId`, `TargetEntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_exemption_rules_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_exemption_rules_user_accounts_CreatedByUserId` FOREIGN KEY (`CreatedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `expense_payments` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `PayerMembershipId` char(36) NOT NULL,
    `Amount` decimal(20,2) NOT NULL,
    `PaidAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_expense_payments_amount_positive` CHECK (`Amount` > 0),
    CONSTRAINT `FK_expense_payments_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_expense_payments_ledger_memberships_LedgerId_PayerMembership~` FOREIGN KEY (`LedgerId`, `PayerMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE TABLE `expense_split_plans` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `StrategyType` varchar(16) NOT NULL,
    `ParticipantCount` int NOT NULL,
    `TotalCents` bigint NOT NULL,
    `RoundingCursorBefore` bigint NOT NULL,
    `RoundingCursorAfter` bigint NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `AK_expense_split_plans_LedgerId_Id` UNIQUE (`LedgerId`, `Id`),
    CONSTRAINT `CK_expense_split_plans_participants` CHECK (`ParticipantCount` > 0),
    CONSTRAINT `FK_expense_split_plans_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE TABLE `notifications` (
    `Id` char(36) NOT NULL,
    `RecipientUserId` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `EntryId` char(36) NULL,
    `Type` varchar(32) NOT NULL,
    `Content` varchar(1000) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `ReadAtUtc` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_notifications_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_notifications_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_notifications_user_accounts_RecipientUserId` FOREIGN KEY (`RecipientUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `settlement_lines` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `DisplayName` varchar(100) NOT NULL,
    `ShareTotalCents` bigint NOT NULL,
    `NetAmountCents` bigint NOT NULL,
    `Currency` char(3) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_settlement_lines_ledger_memberships_LedgerId_MembershipId` FOREIGN KEY (`LedgerId`, `MembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_lines_settlement_reports_LedgerId_ReportId` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE TABLE `settlement_report_entries` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `EntryVersionAtSettlement` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_settlement_report_entries_amount_positive` CHECK (`AmountCents` > 0),
    CONSTRAINT `CK_settlement_report_entries_version_nonnegative` CHECK (`EntryVersionAtSettlement` >= 0),
    CONSTRAINT `FK_settlement_report_entries_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_report_entries_settlement_reports_LedgerId_Report~` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE TABLE `settlement_transfers` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `DebtorMembershipId` char(36) NOT NULL,
    `CreditorMembershipId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `Currency` char(3) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_settlement_transfers_amount_positive` CHECK (`AmountCents` > 0),
    CONSTRAINT `FK_settlement_transfers_ledger_memberships_LedgerId_CreditorMem~` FOREIGN KEY (`LedgerId`, `CreditorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_transfers_ledger_memberships_LedgerId_DebtorMembe~` FOREIGN KEY (`LedgerId`, `DebtorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_transfers_settlement_reports_LedgerId_ReportId` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE TABLE `split_shares` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `SplitPlanId` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `RoundingAdjustmentCents` int NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_split_shares_amount_nonnegative` CHECK (`AmountCents` >= 0),
    CONSTRAINT `FK_split_shares_expense_split_plans_LedgerId_SplitPlanId` FOREIGN KEY (`LedgerId`, `SplitPlanId`) REFERENCES `expense_split_plans` (`LedgerId`, `Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_split_shares_ledger_memberships_LedgerId_MembershipId` FOREIGN KEY (`LedgerId`, `MembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_account_lifecycle_events_ActorUserId_OccurredAtUtc` ON `account_lifecycle_events` (`ActorUserId`, `OccurredAtUtc`);

CREATE INDEX `IX_account_lifecycle_events_UserId_OccurredAtUtc` ON `account_lifecycle_events` (`UserId`, `OccurredAtUtc`);

CREATE INDEX `IX_approval_requests_LedgerId_ApplicantMembershipId` ON `approval_requests` (`LedgerId`, `ApplicantMembershipId`);

CREATE INDEX `IX_approval_requests_LedgerId_EntryId_Status` ON `approval_requests` (`LedgerId`, `EntryId`, `Status`);

CREATE INDEX `IX_approval_requests_LedgerId_ReviewerMembershipId` ON `approval_requests` (`LedgerId`, `ReviewerMembershipId`);

CREATE INDEX `IX_approval_requests_LedgerId_Status` ON `approval_requests` (`LedgerId`, `Status`);

CREATE INDEX `IX_approval_requests_LedgerId_TargetMembershipId_Status` ON `approval_requests` (`LedgerId`, `TargetMembershipId`, `Status`);

CREATE UNIQUE INDEX `UX_approval_requests_pending_entry` ON `approval_requests` (`PendingEntryId`);

CREATE UNIQUE INDEX `UX_approval_requests_pending_membership` ON `approval_requests` (`PendingMembershipId`);

CREATE INDEX `IX_audit_logs_ActorUserId_CreatedAtUtc` ON `audit_logs` (`ActorUserId`, `CreatedAtUtc`);

CREATE INDEX `IX_audit_logs_LedgerId_CreatedAtUtc` ON `audit_logs` (`LedgerId`, `CreatedAtUtc`);

CREATE INDEX `IX_audit_logs_TargetType_TargetId` ON `audit_logs` (`TargetType`, `TargetId`);

CREATE INDEX `IX_auth_bindings_LastUsedAtUtc` ON `auth_bindings` (`LastUsedAtUtc`);

CREATE INDEX `IX_auth_bindings_UnboundByUserId` ON `auth_bindings` (`UnboundByUserId`);

CREATE INDEX `IX_auth_bindings_UserId` ON `auth_bindings` (`UserId`);

CREATE INDEX `IX_auth_bindings_UserId_Status` ON `auth_bindings` (`UserId`, `Status`);

CREATE UNIQUE INDEX `UX_auth_bindings_active_identity` ON `auth_bindings` (`ActiveAuthType`, `ActiveProviderKey`, `ActiveExternalSubject`);

CREATE INDEX `IX_auth_security_events_ActorUserId_OccurredAtUtc` ON `auth_security_events` (`ActorUserId`, `OccurredAtUtc`);

CREATE INDEX `IX_auth_security_events_AuthBindingId_OccurredAtUtc` ON `auth_security_events` (`AuthBindingId`, `OccurredAtUtc`);

CREATE INDEX `IX_auth_security_events_UserId_OccurredAtUtc` ON `auth_security_events` (`UserId`, `OccurredAtUtc`);

CREATE INDEX `IX_auth_sessions_AuthBindingId` ON `auth_sessions` (`AuthBindingId`);

CREATE UNIQUE INDEX `IX_auth_sessions_SessionTokenHash` ON `auth_sessions` (`SessionTokenHash`);

CREATE INDEX `IX_auth_sessions_UserId_ExpiresAtUtc` ON `auth_sessions` (`UserId`, `ExpiresAtUtc`);

CREATE UNIQUE INDEX `IX_change_records_LedgerId_EntryId_ChangeNo` ON `change_records` (`LedgerId`, `EntryId`, `ChangeNo`);

CREATE INDEX `IX_change_records_OperatorUserId` ON `change_records` (`OperatorUserId`);

CREATE INDEX `IX_exemption_rules_CreatedByUserId` ON `exemption_rules` (`CreatedByUserId`);

CREATE INDEX `IX_exemption_rules_LedgerId_Enabled` ON `exemption_rules` (`LedgerId`, `Enabled`);

CREATE INDEX `IX_exemption_rules_LedgerId_TargetEntryId_TargetAction` ON `exemption_rules` (`LedgerId`, `TargetEntryId`, `TargetAction`);

CREATE INDEX `IX_expense_entries_LedgerId_CorrectionOfEntryId` ON `expense_entries` (`LedgerId`, `CorrectionOfEntryId`);

CREATE INDEX `IX_expense_entries_LedgerId_CreatorMembershipId` ON `expense_entries` (`LedgerId`, `CreatorMembershipId`);

CREATE INDEX `IX_expense_entries_LedgerId_OccurredAtUtc` ON `expense_entries` (`LedgerId`, `OccurredAtUtc`);

CREATE INDEX `IX_expense_entries_LedgerId_Status` ON `expense_entries` (`LedgerId`, `Status`);

CREATE UNIQUE INDEX `IX_expense_payments_LedgerId_EntryId_PayerMembershipId` ON `expense_payments` (`LedgerId`, `EntryId`, `PayerMembershipId`);

CREATE INDEX `IX_expense_payments_LedgerId_PayerMembershipId` ON `expense_payments` (`LedgerId`, `PayerMembershipId`);

CREATE UNIQUE INDEX `IX_expense_split_plans_EntryId` ON `expense_split_plans` (`EntryId`);

CREATE INDEX `IX_expense_split_plans_LedgerId_EntryId` ON `expense_split_plans` (`LedgerId`, `EntryId`);

CREATE INDEX `IX_ledger_deletion_requests_LedgerId_Status` ON `ledger_deletion_requests` (`LedgerId`, `Status`);

CREATE INDEX `IX_ledger_deletion_requests_RequestedByUserId` ON `ledger_deletion_requests` (`RequestedByUserId`);

CREATE UNIQUE INDEX `UX_ledger_deletion_requests_cancellation_idempotency` ON `ledger_deletion_requests` (`LedgerId`, `RequestedByUserId`, `CancellationIdempotencyKey`);

CREATE UNIQUE INDEX `UX_ledger_deletion_requests_idempotency` ON `ledger_deletion_requests` (`LedgerId`, `RequestedByUserId`, `IdempotencyKey`);

CREATE UNIQUE INDEX `UX_ledger_deletion_requests_pending` ON `ledger_deletion_requests` (`PendingLedgerId`);

CREATE UNIQUE INDEX `IX_ledger_invitations_InviteCodeHash` ON `ledger_invitations` (`InviteCodeHash`);

CREATE INDEX `IX_ledger_invitations_LedgerId_ExpiresAtUtc` ON `ledger_invitations` (`LedgerId`, `ExpiresAtUtc`);

CREATE INDEX `IX_ledger_invitations_LedgerId_InvitedByMembershipId` ON `ledger_invitations` (`LedgerId`, `InvitedByMembershipId`);

CREATE INDEX `IX_ledger_lifecycle_holds_CreatedByUserId` ON `ledger_lifecycle_holds` (`CreatedByUserId`);

CREATE INDEX `IX_ledger_lifecycle_holds_LedgerId_Status_ExpiresAtUtc` ON `ledger_lifecycle_holds` (`LedgerId`, `Status`, `ExpiresAtUtc`);

CREATE INDEX `IX_ledger_lifecycle_holds_ReleasedByUserId` ON `ledger_lifecycle_holds` (`ReleasedByUserId`);

CREATE INDEX `IX_ledger_memberships_LedgerId_UserId_JoinedAtUtc` ON `ledger_memberships` (`LedgerId`, `UserId`, `JoinedAtUtc`);

CREATE INDEX `IX_ledger_memberships_UserId` ON `ledger_memberships` (`UserId`);

CREATE UNIQUE INDEX `UX_ledger_memberships_active_user` ON `ledger_memberships` (`LedgerId`, `ActiveUserId`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_FromMembershipId` ON `ledger_ownership_transfers` (`LedgerId`, `FromMembershipId`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_Status` ON `ledger_ownership_transfers` (`LedgerId`, `Status`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_ToMembershipId` ON `ledger_ownership_transfers` (`LedgerId`, `ToMembershipId`);

CREATE UNIQUE INDEX `UX_ledger_ownership_transfers_pending` ON `ledger_ownership_transfers` (`PendingLedgerId`);

CREATE INDEX `IX_ledger_purge_records_LedgerIdSnapshot_PurgedAtUtc` ON `ledger_purge_records` (`LedgerIdSnapshot`, `PurgedAtUtc`);

CREATE UNIQUE INDEX `IX_ledger_purge_records_RequestId` ON `ledger_purge_records` (`RequestId`);

CREATE INDEX `IX_ledgers_DeletedByUserId` ON `ledgers` (`DeletedByUserId`);

CREATE INDEX `IX_ledgers_DeletionRequestedByUserId` ON `ledgers` (`DeletionRequestedByUserId`);

CREATE INDEX `IX_ledgers_OwnerUserId` ON `ledgers` (`OwnerUserId`);

CREATE INDEX `IX_ledgers_RetentionUntilUtc` ON `ledgers` (`RetentionUntilUtc`);

CREATE INDEX `IX_ledgers_Status` ON `ledgers` (`Status`);

CREATE INDEX `IX_notifications_LedgerId_EntryId` ON `notifications` (`LedgerId`, `EntryId`);

CREATE INDEX `IX_notifications_RecipientUserId_ReadAtUtc_CreatedAtUtc` ON `notifications` (`RecipientUserId`, `ReadAtUtc`, `CreatedAtUtc`);

CREATE INDEX `IX_rounding_allocation_states_UserId` ON `rounding_allocation_states` (`UserId`);

CREATE INDEX `IX_settlement_lines_LedgerId_MembershipId` ON `settlement_lines` (`LedgerId`, `MembershipId`);

CREATE UNIQUE INDEX `IX_settlement_lines_LedgerId_ReportId_MembershipId` ON `settlement_lines` (`LedgerId`, `ReportId`, `MembershipId`);

CREATE UNIQUE INDEX `IX_settlement_report_entries_EntryId` ON `settlement_report_entries` (`EntryId`);

CREATE INDEX `IX_settlement_report_entries_LedgerId_EntryId` ON `settlement_report_entries` (`LedgerId`, `EntryId`);

CREATE INDEX `IX_settlement_report_entries_LedgerId_ReportId` ON `settlement_report_entries` (`LedgerId`, `ReportId`);

CREATE INDEX `IX_settlement_reports_LedgerId_GeneratedAtUtc` ON `settlement_reports` (`LedgerId`, `GeneratedAtUtc`);

CREATE INDEX `IX_settlement_reports_LedgerId_GeneratedByMembershipId` ON `settlement_reports` (`LedgerId`, `GeneratedByMembershipId`);

CREATE UNIQUE INDEX `IX_settlement_reports_LedgerId_IdempotencyKey` ON `settlement_reports` (`LedgerId`, `IdempotencyKey`);

CREATE INDEX `IX_settlement_transfers_LedgerId_CreditorMembershipId` ON `settlement_transfers` (`LedgerId`, `CreditorMembershipId`);

CREATE INDEX `IX_settlement_transfers_LedgerId_DebtorMembershipId` ON `settlement_transfers` (`LedgerId`, `DebtorMembershipId`);

CREATE UNIQUE INDEX `UX_settlement_transfers_report_parties` ON `settlement_transfers` (`LedgerId`, `ReportId`, `DebtorMembershipId`, `CreditorMembershipId`);

CREATE INDEX `IX_split_shares_LedgerId_MembershipId` ON `split_shares` (`LedgerId`, `MembershipId`);

CREATE UNIQUE INDEX `IX_split_shares_LedgerId_SplitPlanId_MembershipId` ON `split_shares` (`LedgerId`, `SplitPlanId`, `MembershipId`);

CREATE INDEX `IX_user_accounts_DeletionRequestedAtUtc` ON `user_accounts` (`DeletionRequestedAtUtc`);

CREATE INDEX `IX_user_accounts_Status` ON `user_accounts` (`Status`);

CREATE UNIQUE INDEX `UX_user_accounts_active_normalized_username` ON `user_accounts` (`ActiveNormalizedUsername`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261129115716_InitialMySqlSchema', '10.0.15');

COMMIT;

