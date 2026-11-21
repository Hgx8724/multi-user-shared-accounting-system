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
    `RefreshTokenHash` varchar(128) NOT NULL,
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
    `PendingLedgerId` char(36) AS (CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ledger_deletion_requests_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_deletion_requests_user_accounts_RequestedByUserId` FOREIGN KEY (`RequestedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `ledger_memberships` (
    `Id` char(36) NOT NULL,
    `LedgerId` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Remark` varchar(500) NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ledger_memberships_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_memberships_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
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
    CONSTRAINT `CK_expense_entries_amount_min` CHECK (`Amount` >= 0.01),
    CONSTRAINT `FK_expense_entries_expense_entries_CorrectionOfEntryId` FOREIGN KEY (`CorrectionOfEntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_expense_entries_ledger_memberships_CreatorMembershipId` FOREIGN KEY (`CreatorMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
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
    CONSTRAINT `FK_ledger_invitations_ledger_memberships_InvitedByMembershipId` FOREIGN KEY (`InvitedByMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_invitations_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `membership_periods` (
    `Id` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `Role` varchar(16) NOT NULL,
    `JoinedAtUtc` datetime(6) NOT NULL,
    `LeftAtUtc` datetime(6) NULL,
    `Status` varchar(16) NOT NULL,
    `ActiveMembershipId` char(36) AS (CASE WHEN `Status` = 'Active' THEN `MembershipId` ELSE NULL END) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_membership_periods_ledger_memberships_MembershipId` FOREIGN KEY (`MembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `rounding_allocation_states` (
    `LedgerId` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `Numerator` longtext NOT NULL,
    `Denominator` longtext NOT NULL,
    `UpdatedAtUtc` datetime(6) NOT NULL,
    `Version` bigint NOT NULL,
    PRIMARY KEY (`LedgerId`, `MembershipId`),
    CONSTRAINT `FK_rounding_allocation_states_ledger_memberships_MembershipId` FOREIGN KEY (`MembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_rounding_allocation_states_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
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
    CONSTRAINT `FK_settlement_reports_ledger_memberships_GeneratedByMembershipId` FOREIGN KEY (`GeneratedByMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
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
    CONSTRAINT `FK_approval_requests_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_ApplicantMembershipId` FOREIGN KEY (`ApplicantMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_ReviewerMembershipId` FOREIGN KEY (`ReviewerMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledger_memberships_TargetMembershipId` FOREIGN KEY (`TargetMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_approval_requests_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `change_records` (
    `Id` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `ChangeNo` bigint NOT NULL,
    `OperatorUserId` char(36) NOT NULL,
    `ChangedAtUtc` datetime(6) NOT NULL,
    `BeforeSnapshot` json NOT NULL,
    `AfterSnapshot` json NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_change_records_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE CASCADE,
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
    CONSTRAINT `FK_exemption_rules_expense_entries_TargetEntryId` FOREIGN KEY (`TargetEntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_exemption_rules_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_exemption_rules_user_accounts_CreatedByUserId` FOREIGN KEY (`CreatedByUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `expense_payments` (
    `Id` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `PayerMembershipId` char(36) NOT NULL,
    `Amount` decimal(20,2) NOT NULL,
    `PaidAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_expense_payments_amount_positive` CHECK (`Amount` > 0),
    CONSTRAINT `FK_expense_payments_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_expense_payments_ledger_memberships_PayerMembershipId` FOREIGN KEY (`PayerMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `expense_split_plans` (
    `Id` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `StrategyType` varchar(16) NOT NULL,
    `ParticipantCount` int NOT NULL,
    `TotalCents` bigint NOT NULL,
    `RoundingCursorBefore` bigint NOT NULL,
    `RoundingCursorAfter` bigint NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_expense_split_plans_participants` CHECK (`ParticipantCount` > 0),
    CONSTRAINT `FK_expense_split_plans_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE CASCADE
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
    CONSTRAINT `FK_notifications_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_notifications_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_notifications_user_accounts_RecipientUserId` FOREIGN KEY (`RecipientUserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `settlement_lines` (
    `Id` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `DisplayName` varchar(100) NOT NULL,
    `ShareTotalCents` bigint NOT NULL,
    `NetAmountCents` bigint NOT NULL,
    `Currency` char(3) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_settlement_lines_ledger_memberships_MembershipId` FOREIGN KEY (`MembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_lines_settlement_reports_ReportId` FOREIGN KEY (`ReportId`) REFERENCES `settlement_reports` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `settlement_transfers` (
    `Id` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `DebtorMembershipId` char(36) NOT NULL,
    `CreditorMembershipId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `Status` varchar(32) NOT NULL,
    `Currency` char(3) NOT NULL,
    `CreatedAtUtc` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_settlement_transfers_amount_positive` CHECK (`AmountCents` > 0),
    CONSTRAINT `FK_settlement_transfers_ledger_memberships_CreditorMembershipId` FOREIGN KEY (`CreditorMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_transfers_ledger_memberships_DebtorMembershipId` FOREIGN KEY (`DebtorMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_transfers_settlement_reports_ReportId` FOREIGN KEY (`ReportId`) REFERENCES `settlement_reports` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `split_shares` (
    `Id` char(36) NOT NULL,
    `SplitPlanId` char(36) NOT NULL,
    `MembershipId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `RoundingAdjustmentCents` int NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_split_shares_amount_nonnegative` CHECK (`AmountCents` >= 0),
    CONSTRAINT `FK_split_shares_expense_split_plans_SplitPlanId` FOREIGN KEY (`SplitPlanId`) REFERENCES `expense_split_plans` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_split_shares_ledger_memberships_MembershipId` FOREIGN KEY (`MembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_account_lifecycle_events_ActorUserId_OccurredAtUtc` ON `account_lifecycle_events` (`ActorUserId`, `OccurredAtUtc`);

CREATE INDEX `IX_account_lifecycle_events_UserId_OccurredAtUtc` ON `account_lifecycle_events` (`UserId`, `OccurredAtUtc`);

CREATE INDEX `IX_approval_requests_ApplicantMembershipId` ON `approval_requests` (`ApplicantMembershipId`);

CREATE INDEX `IX_approval_requests_EntryId_Status` ON `approval_requests` (`EntryId`, `Status`);

CREATE INDEX `IX_approval_requests_LedgerId_Status` ON `approval_requests` (`LedgerId`, `Status`);

CREATE INDEX `IX_approval_requests_ReviewerMembershipId` ON `approval_requests` (`ReviewerMembershipId`);

CREATE INDEX `IX_approval_requests_TargetMembershipId_Status` ON `approval_requests` (`TargetMembershipId`, `Status`);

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

CREATE UNIQUE INDEX `IX_auth_sessions_RefreshTokenHash` ON `auth_sessions` (`RefreshTokenHash`);

CREATE INDEX `IX_auth_sessions_UserId_ExpiresAtUtc` ON `auth_sessions` (`UserId`, `ExpiresAtUtc`);

CREATE UNIQUE INDEX `IX_change_records_EntryId_ChangeNo` ON `change_records` (`EntryId`, `ChangeNo`);

CREATE INDEX `IX_change_records_OperatorUserId` ON `change_records` (`OperatorUserId`);

CREATE INDEX `IX_exemption_rules_CreatedByUserId` ON `exemption_rules` (`CreatedByUserId`);

CREATE INDEX `IX_exemption_rules_LedgerId_Enabled` ON `exemption_rules` (`LedgerId`, `Enabled`);

CREATE INDEX `IX_exemption_rules_TargetEntryId_TargetAction` ON `exemption_rules` (`TargetEntryId`, `TargetAction`);

CREATE INDEX `IX_expense_entries_CorrectionOfEntryId` ON `expense_entries` (`CorrectionOfEntryId`);

CREATE INDEX `IX_expense_entries_CreatorMembershipId` ON `expense_entries` (`CreatorMembershipId`);

CREATE INDEX `IX_expense_entries_LedgerId_OccurredAtUtc` ON `expense_entries` (`LedgerId`, `OccurredAtUtc`);

CREATE INDEX `IX_expense_entries_LedgerId_Status` ON `expense_entries` (`LedgerId`, `Status`);

CREATE UNIQUE INDEX `IX_expense_payments_EntryId_PayerMembershipId` ON `expense_payments` (`EntryId`, `PayerMembershipId`);

CREATE INDEX `IX_expense_payments_PayerMembershipId` ON `expense_payments` (`PayerMembershipId`);

CREATE UNIQUE INDEX `IX_expense_split_plans_EntryId` ON `expense_split_plans` (`EntryId`);

CREATE INDEX `IX_ledger_deletion_requests_LedgerId_Status` ON `ledger_deletion_requests` (`LedgerId`, `Status`);

CREATE INDEX `IX_ledger_deletion_requests_RequestedByUserId` ON `ledger_deletion_requests` (`RequestedByUserId`);

CREATE UNIQUE INDEX `UX_ledger_deletion_requests_pending` ON `ledger_deletion_requests` (`PendingLedgerId`);

CREATE UNIQUE INDEX `IX_ledger_invitations_InviteCodeHash` ON `ledger_invitations` (`InviteCodeHash`);

CREATE INDEX `IX_ledger_invitations_InvitedByMembershipId` ON `ledger_invitations` (`InvitedByMembershipId`);

CREATE INDEX `IX_ledger_invitations_LedgerId_ExpiresAtUtc` ON `ledger_invitations` (`LedgerId`, `ExpiresAtUtc`);

CREATE UNIQUE INDEX `IX_ledger_memberships_LedgerId_UserId` ON `ledger_memberships` (`LedgerId`, `UserId`);

CREATE INDEX `IX_ledger_memberships_UserId` ON `ledger_memberships` (`UserId`);

CREATE INDEX `IX_ledger_purge_records_LedgerIdSnapshot_PurgedAtUtc` ON `ledger_purge_records` (`LedgerIdSnapshot`, `PurgedAtUtc`);

CREATE UNIQUE INDEX `IX_ledger_purge_records_RequestId` ON `ledger_purge_records` (`RequestId`);

CREATE INDEX `IX_ledgers_DeletedByUserId` ON `ledgers` (`DeletedByUserId`);

CREATE INDEX `IX_ledgers_DeletionRequestedByUserId` ON `ledgers` (`DeletionRequestedByUserId`);

CREATE INDEX `IX_ledgers_OwnerUserId` ON `ledgers` (`OwnerUserId`);

CREATE INDEX `IX_ledgers_RetentionUntilUtc` ON `ledgers` (`RetentionUntilUtc`);

CREATE INDEX `IX_ledgers_Status` ON `ledgers` (`Status`);

CREATE INDEX `IX_membership_periods_JoinedAtUtc` ON `membership_periods` (`JoinedAtUtc`);

CREATE INDEX `IX_membership_periods_MembershipId_Status` ON `membership_periods` (`MembershipId`, `Status`);

CREATE UNIQUE INDEX `UX_membership_periods_active` ON `membership_periods` (`ActiveMembershipId`);

CREATE INDEX `IX_notifications_EntryId` ON `notifications` (`EntryId`);

CREATE INDEX `IX_notifications_LedgerId` ON `notifications` (`LedgerId`);

CREATE INDEX `IX_notifications_RecipientUserId_ReadAtUtc_CreatedAtUtc` ON `notifications` (`RecipientUserId`, `ReadAtUtc`, `CreatedAtUtc`);

CREATE INDEX `IX_rounding_allocation_states_MembershipId` ON `rounding_allocation_states` (`MembershipId`);

CREATE INDEX `IX_settlement_lines_MembershipId` ON `settlement_lines` (`MembershipId`);

CREATE UNIQUE INDEX `IX_settlement_lines_ReportId_MembershipId` ON `settlement_lines` (`ReportId`, `MembershipId`);

CREATE INDEX `IX_settlement_reports_GeneratedByMembershipId` ON `settlement_reports` (`GeneratedByMembershipId`);

CREATE INDEX `IX_settlement_reports_LedgerId_GeneratedAtUtc` ON `settlement_reports` (`LedgerId`, `GeneratedAtUtc`);

CREATE UNIQUE INDEX `IX_settlement_reports_LedgerId_IdempotencyKey` ON `settlement_reports` (`LedgerId`, `IdempotencyKey`);

CREATE INDEX `IX_settlement_transfers_CreditorMembershipId` ON `settlement_transfers` (`CreditorMembershipId`);

CREATE INDEX `IX_settlement_transfers_DebtorMembershipId` ON `settlement_transfers` (`DebtorMembershipId`);

CREATE UNIQUE INDEX `UX_settlement_transfers_report_parties` ON `settlement_transfers` (`ReportId`, `DebtorMembershipId`, `CreditorMembershipId`);

CREATE INDEX `IX_split_shares_MembershipId` ON `split_shares` (`MembershipId`);

CREATE UNIQUE INDEX `IX_split_shares_SplitPlanId_MembershipId` ON `split_shares` (`SplitPlanId`, `MembershipId`);

CREATE INDEX `IX_user_accounts_DeletionRequestedAtUtc` ON `user_accounts` (`DeletionRequestedAtUtc`);

CREATE UNIQUE INDEX `IX_user_accounts_NormalizedUsername` ON `user_accounts` (`NormalizedUsername`);

CREATE INDEX `IX_user_accounts_Status` ON `user_accounts` (`Status`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261115075130_InitialMySqlSchema', '10.0.15');

ALTER TABLE `settlement_transfers` DROP COLUMN `Status`;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261121083006_RemoveSettlementTransferStatus', '10.0.15');

CREATE TABLE `settlement_report_entries` (
    `Id` char(36) NOT NULL,
    `ReportId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `AmountCents` bigint NOT NULL,
    `EntryVersionAtSettlement` bigint NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `CK_settlement_report_entries_amount_positive` CHECK (`AmountCents` > 0),
    CONSTRAINT `CK_settlement_report_entries_version_nonnegative` CHECK (`EntryVersionAtSettlement` >= 0),
    CONSTRAINT `FK_settlement_report_entries_expense_entries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `expense_entries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_settlement_report_entries_settlement_reports_ReportId` FOREIGN KEY (`ReportId`) REFERENCES `settlement_reports` (`Id`) ON DELETE CASCADE
);

CREATE UNIQUE INDEX `IX_settlement_report_entries_EntryId` ON `settlement_report_entries` (`EntryId`);

CREATE INDEX `IX_settlement_report_entries_ReportId` ON `settlement_report_entries` (`ReportId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261121084803_AddSettlementReportEntry', '10.0.15');

ALTER TABLE `rounding_allocation_states` DROP CONSTRAINT `FK_rounding_allocation_states_ledger_memberships_MembershipId`;

DROP TABLE `membership_periods`;

DROP INDEX IX_ledger_memberships_LedgerId_UserId ON ledger_memberships;

ALTER TABLE `rounding_allocation_states` DROP COLUMN `MembershipId`;

ALTER TABLE `rounding_allocation_states` ADD `UserId` char(36) NOT NULL;

CREATE INDEX `IX_rounding_allocation_states_UserId` ON `rounding_allocation_states` (`UserId`);

ALTER TABLE `ledger_memberships` ADD `JoinedAtUtc` datetime(6) NOT NULL;

ALTER TABLE `ledger_memberships` ADD `LeftAtUtc` datetime(6) NULL;

ALTER TABLE `ledger_memberships` ADD `Role` varchar(16) NOT NULL;

ALTER TABLE `ledger_memberships` ADD `ActiveUserId` char(36) AS (CASE WHEN `Status` = 'Active' THEN `UserId` ELSE NULL END) NULL;

CREATE INDEX `IX_ledger_memberships_LedgerId_UserId_JoinedAtUtc` ON `ledger_memberships` (`LedgerId`, `UserId`, `JoinedAtUtc`);

CREATE UNIQUE INDEX `UX_ledger_memberships_active_user` ON `ledger_memberships` (`LedgerId`, `ActiveUserId`);

ALTER TABLE `ledger_memberships` ADD CONSTRAINT `CK_ledger_memberships_active_period` CHECK (`Status` <> 'Active' OR `LeftAtUtc` IS NULL);

ALTER TABLE `ledger_memberships` ADD CONSTRAINT `CK_ledger_memberships_inactive_period` CHECK (`Status` <> 'Inactive' OR `LeftAtUtc` IS NOT NULL);

ALTER TABLE `ledger_memberships` ADD CONSTRAINT `CK_ledger_memberships_period_order` CHECK (`LeftAtUtc` IS NULL OR `LeftAtUtc` >= `JoinedAtUtc`);

ALTER TABLE `rounding_allocation_states` ADD CONSTRAINT `FK_rounding_allocation_states_user_accounts_UserId` FOREIGN KEY (`UserId`) REFERENCES `user_accounts` (`Id`) ON DELETE RESTRICT;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261121102004_MergeMembershipPeriodIntoLedgerMembership', '10.0.15');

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
    CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_FromMembership~` FOREIGN KEY (`FromMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_ToMembershipId` FOREIGN KEY (`ToMembershipId`) REFERENCES `ledger_memberships` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ledger_ownership_transfers_ledgers_LedgerId` FOREIGN KEY (`LedgerId`) REFERENCES `ledgers` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_ledger_lifecycle_holds_CreatedByUserId` ON `ledger_lifecycle_holds` (`CreatedByUserId`);

CREATE INDEX `IX_ledger_lifecycle_holds_LedgerId_Status_ExpiresAtUtc` ON `ledger_lifecycle_holds` (`LedgerId`, `Status`, `ExpiresAtUtc`);

CREATE INDEX `IX_ledger_lifecycle_holds_ReleasedByUserId` ON `ledger_lifecycle_holds` (`ReleasedByUserId`);

CREATE INDEX `IX_ledger_ownership_transfers_FromMembershipId` ON `ledger_ownership_transfers` (`FromMembershipId`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_Status` ON `ledger_ownership_transfers` (`LedgerId`, `Status`);

CREATE INDEX `IX_ledger_ownership_transfers_ToMembershipId` ON `ledger_ownership_transfers` (`ToMembershipId`);

CREATE UNIQUE INDEX `UX_ledger_ownership_transfers_pending` ON `ledger_ownership_transfers` (`PendingLedgerId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261121105049_AddLedgerLifecycleControls', '10.0.15');

ALTER TABLE `approval_requests` DROP CONSTRAINT `FK_approval_requests_expense_entries_EntryId`;

ALTER TABLE `approval_requests` DROP CONSTRAINT `FK_approval_requests_ledger_memberships_ApplicantMembershipId`;

ALTER TABLE `approval_requests` DROP CONSTRAINT `FK_approval_requests_ledger_memberships_ReviewerMembershipId`;

ALTER TABLE `approval_requests` DROP CONSTRAINT `FK_approval_requests_ledger_memberships_TargetMembershipId`;

ALTER TABLE `change_records` DROP CONSTRAINT `FK_change_records_expense_entries_EntryId`;

ALTER TABLE `exemption_rules` DROP CONSTRAINT `FK_exemption_rules_expense_entries_TargetEntryId`;

ALTER TABLE `expense_entries` DROP CONSTRAINT `FK_expense_entries_expense_entries_CorrectionOfEntryId`;

ALTER TABLE `expense_entries` DROP CONSTRAINT `FK_expense_entries_ledger_memberships_CreatorMembershipId`;

ALTER TABLE `expense_payments` DROP CONSTRAINT `FK_expense_payments_expense_entries_EntryId`;

ALTER TABLE `expense_payments` DROP CONSTRAINT `FK_expense_payments_ledger_memberships_PayerMembershipId`;

ALTER TABLE `expense_split_plans` DROP CONSTRAINT `FK_expense_split_plans_expense_entries_EntryId`;

ALTER TABLE `ledger_invitations` DROP CONSTRAINT `FK_ledger_invitations_ledger_memberships_InvitedByMembershipId`;

ALTER TABLE `ledger_ownership_transfers` DROP CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_FromMembership~`;

ALTER TABLE `ledger_ownership_transfers` DROP CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_ToMembershipId`;

ALTER TABLE `notifications` DROP CONSTRAINT `FK_notifications_expense_entries_EntryId`;

ALTER TABLE `settlement_lines` DROP CONSTRAINT `FK_settlement_lines_ledger_memberships_MembershipId`;

ALTER TABLE `settlement_lines` DROP CONSTRAINT `FK_settlement_lines_settlement_reports_ReportId`;

ALTER TABLE `settlement_report_entries` DROP CONSTRAINT `FK_settlement_report_entries_expense_entries_EntryId`;

ALTER TABLE `settlement_report_entries` DROP CONSTRAINT `FK_settlement_report_entries_settlement_reports_ReportId`;

ALTER TABLE `settlement_reports` DROP CONSTRAINT `FK_settlement_reports_ledger_memberships_GeneratedByMembershipId`;

ALTER TABLE `settlement_transfers` DROP CONSTRAINT `FK_settlement_transfers_ledger_memberships_CreditorMembershipId`;

ALTER TABLE `settlement_transfers` DROP CONSTRAINT `FK_settlement_transfers_ledger_memberships_DebtorMembershipId`;

ALTER TABLE `settlement_transfers` DROP CONSTRAINT `FK_settlement_transfers_settlement_reports_ReportId`;

ALTER TABLE `split_shares` DROP CONSTRAINT `FK_split_shares_expense_split_plans_SplitPlanId`;

ALTER TABLE `split_shares` DROP CONSTRAINT `FK_split_shares_ledger_memberships_MembershipId`;

DROP INDEX IX_split_shares_MembershipId ON split_shares;

DROP INDEX IX_split_shares_SplitPlanId_MembershipId ON split_shares;

DROP INDEX IX_settlement_transfers_CreditorMembershipId ON settlement_transfers;

DROP INDEX IX_settlement_transfers_DebtorMembershipId ON settlement_transfers;

DROP INDEX UX_settlement_transfers_report_parties ON settlement_transfers;

DROP INDEX IX_settlement_reports_GeneratedByMembershipId ON settlement_reports;

DROP INDEX IX_settlement_report_entries_ReportId ON settlement_report_entries;

DROP INDEX IX_settlement_lines_MembershipId ON settlement_lines;

DROP INDEX IX_settlement_lines_ReportId_MembershipId ON settlement_lines;

DROP INDEX IX_notifications_EntryId ON notifications;

DROP INDEX IX_notifications_LedgerId ON notifications;

DROP INDEX IX_ledger_ownership_transfers_FromMembershipId ON ledger_ownership_transfers;

DROP INDEX IX_ledger_ownership_transfers_ToMembershipId ON ledger_ownership_transfers;

DROP INDEX IX_ledger_invitations_InvitedByMembershipId ON ledger_invitations;

DROP INDEX IX_expense_payments_EntryId_PayerMembershipId ON expense_payments;

DROP INDEX IX_expense_payments_PayerMembershipId ON expense_payments;

DROP INDEX IX_expense_entries_CorrectionOfEntryId ON expense_entries;

DROP INDEX IX_expense_entries_CreatorMembershipId ON expense_entries;

DROP INDEX IX_exemption_rules_TargetEntryId_TargetAction ON exemption_rules;

DROP INDEX IX_change_records_EntryId_ChangeNo ON change_records;

DROP INDEX IX_approval_requests_ApplicantMembershipId ON approval_requests;

DROP INDEX IX_approval_requests_EntryId_Status ON approval_requests;

DROP INDEX IX_approval_requests_ReviewerMembershipId ON approval_requests;

DROP INDEX IX_approval_requests_TargetMembershipId_Status ON approval_requests;

ALTER TABLE `split_shares` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `settlement_transfers` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `settlement_report_entries` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `settlement_lines` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `expense_split_plans` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `expense_payments` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `change_records` ADD `LedgerId` char(36) NOT NULL;

ALTER TABLE `settlement_reports` ADD CONSTRAINT `AK_settlement_reports_LedgerId_Id` UNIQUE (`LedgerId`, `Id`);

ALTER TABLE `ledger_memberships` ADD CONSTRAINT `AK_ledger_memberships_LedgerId_Id` UNIQUE (`LedgerId`, `Id`);

ALTER TABLE `expense_split_plans` ADD CONSTRAINT `AK_expense_split_plans_LedgerId_Id` UNIQUE (`LedgerId`, `Id`);

ALTER TABLE `expense_entries` ADD CONSTRAINT `AK_expense_entries_LedgerId_Id` UNIQUE (`LedgerId`, `Id`);

CREATE INDEX `IX_split_shares_LedgerId_MembershipId` ON `split_shares` (`LedgerId`, `MembershipId`);

CREATE UNIQUE INDEX `IX_split_shares_LedgerId_SplitPlanId_MembershipId` ON `split_shares` (`LedgerId`, `SplitPlanId`, `MembershipId`);

CREATE INDEX `IX_settlement_transfers_LedgerId_CreditorMembershipId` ON `settlement_transfers` (`LedgerId`, `CreditorMembershipId`);

CREATE INDEX `IX_settlement_transfers_LedgerId_DebtorMembershipId` ON `settlement_transfers` (`LedgerId`, `DebtorMembershipId`);

CREATE UNIQUE INDEX `UX_settlement_transfers_report_parties` ON `settlement_transfers` (`LedgerId`, `ReportId`, `DebtorMembershipId`, `CreditorMembershipId`);

CREATE INDEX `IX_settlement_reports_LedgerId_GeneratedByMembershipId` ON `settlement_reports` (`LedgerId`, `GeneratedByMembershipId`);

CREATE INDEX `IX_settlement_report_entries_LedgerId_EntryId` ON `settlement_report_entries` (`LedgerId`, `EntryId`);

CREATE INDEX `IX_settlement_report_entries_LedgerId_ReportId` ON `settlement_report_entries` (`LedgerId`, `ReportId`);

CREATE INDEX `IX_settlement_lines_LedgerId_MembershipId` ON `settlement_lines` (`LedgerId`, `MembershipId`);

CREATE UNIQUE INDEX `IX_settlement_lines_LedgerId_ReportId_MembershipId` ON `settlement_lines` (`LedgerId`, `ReportId`, `MembershipId`);

CREATE INDEX `IX_notifications_LedgerId_EntryId` ON `notifications` (`LedgerId`, `EntryId`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_FromMembershipId` ON `ledger_ownership_transfers` (`LedgerId`, `FromMembershipId`);

CREATE INDEX `IX_ledger_ownership_transfers_LedgerId_ToMembershipId` ON `ledger_ownership_transfers` (`LedgerId`, `ToMembershipId`);

CREATE INDEX `IX_ledger_invitations_LedgerId_InvitedByMembershipId` ON `ledger_invitations` (`LedgerId`, `InvitedByMembershipId`);

CREATE INDEX `IX_expense_split_plans_LedgerId_EntryId` ON `expense_split_plans` (`LedgerId`, `EntryId`);

CREATE UNIQUE INDEX `IX_expense_payments_LedgerId_EntryId_PayerMembershipId` ON `expense_payments` (`LedgerId`, `EntryId`, `PayerMembershipId`);

CREATE INDEX `IX_expense_payments_LedgerId_PayerMembershipId` ON `expense_payments` (`LedgerId`, `PayerMembershipId`);

CREATE INDEX `IX_expense_entries_LedgerId_CorrectionOfEntryId` ON `expense_entries` (`LedgerId`, `CorrectionOfEntryId`);

CREATE INDEX `IX_expense_entries_LedgerId_CreatorMembershipId` ON `expense_entries` (`LedgerId`, `CreatorMembershipId`);

CREATE INDEX `IX_exemption_rules_LedgerId_TargetEntryId_TargetAction` ON `exemption_rules` (`LedgerId`, `TargetEntryId`, `TargetAction`);

CREATE UNIQUE INDEX `IX_change_records_LedgerId_EntryId_ChangeNo` ON `change_records` (`LedgerId`, `EntryId`, `ChangeNo`);

CREATE INDEX `IX_approval_requests_LedgerId_ApplicantMembershipId` ON `approval_requests` (`LedgerId`, `ApplicantMembershipId`);

CREATE INDEX `IX_approval_requests_LedgerId_EntryId_Status` ON `approval_requests` (`LedgerId`, `EntryId`, `Status`);

CREATE INDEX `IX_approval_requests_LedgerId_ReviewerMembershipId` ON `approval_requests` (`LedgerId`, `ReviewerMembershipId`);

CREATE INDEX `IX_approval_requests_LedgerId_TargetMembershipId_Status` ON `approval_requests` (`LedgerId`, `TargetMembershipId`, `Status`);

ALTER TABLE `approval_requests` ADD CONSTRAINT `FK_approval_requests_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `approval_requests` ADD CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_ApplicantMembe~` FOREIGN KEY (`LedgerId`, `ApplicantMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `approval_requests` ADD CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_ReviewerMember~` FOREIGN KEY (`LedgerId`, `ReviewerMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `approval_requests` ADD CONSTRAINT `FK_approval_requests_ledger_memberships_LedgerId_TargetMembersh~` FOREIGN KEY (`LedgerId`, `TargetMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `change_records` ADD CONSTRAINT `FK_change_records_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `exemption_rules` ADD CONSTRAINT `FK_exemption_rules_expense_entries_LedgerId_TargetEntryId` FOREIGN KEY (`LedgerId`, `TargetEntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `expense_entries` ADD CONSTRAINT `FK_expense_entries_expense_entries_LedgerId_CorrectionOfEntryId` FOREIGN KEY (`LedgerId`, `CorrectionOfEntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `expense_entries` ADD CONSTRAINT `FK_expense_entries_ledger_memberships_LedgerId_CreatorMembershi~` FOREIGN KEY (`LedgerId`, `CreatorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `expense_payments` ADD CONSTRAINT `FK_expense_payments_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `expense_payments` ADD CONSTRAINT `FK_expense_payments_ledger_memberships_LedgerId_PayerMembership~` FOREIGN KEY (`LedgerId`, `PayerMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `expense_split_plans` ADD CONSTRAINT `FK_expense_split_plans_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `ledger_invitations` ADD CONSTRAINT `FK_ledger_invitations_ledger_memberships_LedgerId_InvitedByMemb~` FOREIGN KEY (`LedgerId`, `InvitedByMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `ledger_ownership_transfers` ADD CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_LedgerId_FromM~` FOREIGN KEY (`LedgerId`, `FromMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `ledger_ownership_transfers` ADD CONSTRAINT `FK_ledger_ownership_transfers_ledger_memberships_LedgerId_ToMem~` FOREIGN KEY (`LedgerId`, `ToMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `notifications` ADD CONSTRAINT `FK_notifications_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_lines` ADD CONSTRAINT `FK_settlement_lines_ledger_memberships_LedgerId_MembershipId` FOREIGN KEY (`LedgerId`, `MembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_lines` ADD CONSTRAINT `FK_settlement_lines_settlement_reports_LedgerId_ReportId` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_report_entries` ADD CONSTRAINT `FK_settlement_report_entries_expense_entries_LedgerId_EntryId` FOREIGN KEY (`LedgerId`, `EntryId`) REFERENCES `expense_entries` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_report_entries` ADD CONSTRAINT `FK_settlement_report_entries_settlement_reports_LedgerId_Report~` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_reports` ADD CONSTRAINT `FK_settlement_reports_ledger_memberships_LedgerId_GeneratedByMe~` FOREIGN KEY (`LedgerId`, `GeneratedByMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_transfers` ADD CONSTRAINT `FK_settlement_transfers_ledger_memberships_LedgerId_CreditorMem~` FOREIGN KEY (`LedgerId`, `CreditorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_transfers` ADD CONSTRAINT `FK_settlement_transfers_ledger_memberships_LedgerId_DebtorMembe~` FOREIGN KEY (`LedgerId`, `DebtorMembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `settlement_transfers` ADD CONSTRAINT `FK_settlement_transfers_settlement_reports_LedgerId_ReportId` FOREIGN KEY (`LedgerId`, `ReportId`) REFERENCES `settlement_reports` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `split_shares` ADD CONSTRAINT `FK_split_shares_expense_split_plans_LedgerId_SplitPlanId` FOREIGN KEY (`LedgerId`, `SplitPlanId`) REFERENCES `expense_split_plans` (`LedgerId`, `Id`) ON DELETE CASCADE;

ALTER TABLE `split_shares` ADD CONSTRAINT `FK_split_shares_ledger_memberships_LedgerId_MembershipId` FOREIGN KEY (`LedgerId`, `MembershipId`) REFERENCES `ledger_memberships` (`LedgerId`, `Id`) ON DELETE CASCADE;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261121111339_AddLedgerScopedCompositeForeignKeys', '10.0.15');

COMMIT;

