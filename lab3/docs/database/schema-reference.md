# 数据库表关系与约束参考

- 数据库：MySQL 8.0+
- EF Core：通过 `ExpenseSplitDbContext` 配置
- 应用表：26 张
- 账本级数据使用 `LedgerId` 隔离
- 账目、成员、分摊方案和结算报告提供 `(LedgerId, Id)` 候选键
- 子表使用 `(LedgerId, 业务 ID)` 复合外键，禁止跨账本引用

## 1. 关系总览

```text
UserAccount
  ├── AuthBinding
  │     ├── AuthSession
  │     └── AuthSecurityEvent
  ├── AccountLifecycleEvent
  ├── Ledger（Owner/Deletion）
  └── LedgerMembership
        ├── ExpenseEntry（Creator）
        ├── ExpensePayment（Payer）
        ├── SplitShare
        ├── ApprovalRequest
        ├── LedgerInvitation
        ├── SettlementReport
        ├── SettlementLine
        ├── SettlementTransfer
        └── LedgerOwnershipTransfer

Ledger
  ├── LedgerMembership
  ├── LedgerInvitation
  ├── LedgerDeletionRequest
  ├── LedgerLifecycleHold
  ├── LedgerOwnershipTransfer
  ├── ExpenseEntry
  ├── ExpenseSplitPlan
  ├── ExemptionRule
  ├── RoundingAllocationState
  ├── SettlementReport
  ├── AuditLog
  └── Notification

ExpenseEntry
  ├── ExpensePayment
  ├── ExpenseSplitPlan
  │     └── SplitShare
  ├── ApprovalRequest
  ├── ChangeRecord
  ├── SettlementReportEntry
  ├── Notification
  └── ExpenseEntry（Correction）

SettlementReport
  ├── SettlementReportEntry
  ├── SettlementLine
  └── SettlementTransfer
```

## 2. 身份与认证

| 表 | 主键/候选键 | 主要关系与约束 |
|---|---|---|
| `user_accounts` | PK `Id` | 被认证绑定、会话、安全事件、生命周期、账本所有者、成员关系等引用 |
| `auth_bindings` | PK `Id` | `UserId -> user_accounts.Id` CASCADE；`UnboundByUserId -> user_accounts.Id` RESTRICT |
| `auth_sessions` | PK `Id` | `UserId -> user_accounts.Id` CASCADE；`AuthBindingId -> auth_bindings.Id` RESTRICT |
| `auth_security_events` | PK `Id` | `UserId`、`ActorUserId`、`AuthBindingId` 均为可空 RESTRICT |
| `account_lifecycle_events` | PK `Id` | `UserId -> user_accounts.Id` RESTRICT；`ActorUserId` 可空 RESTRICT |

重要约束：

- `user_accounts.ActiveNormalizedUsername` 是生成列：非 `Closed` 账号取 `NormalizedUsername`，`Closed` 账号为 `NULL`；该列唯一索引保证只有未注销账号占用用户名，故 `Closed` 账号的用户名可复用。
- `Closed` 账号必须同时具有注销请求时间和完成时间。
- 同一 `(AuthType, ProviderKey, ExternalSubject)` 最多一条 Active 绑定。
- `Password` 绑定必须有 `SecretHash`。
- Active 绑定必须有验证时间；Revoked 绑定必须有解绑时间。
- `auth_sessions.SessionTokenHash` 唯一，存储 Bearer 会话令牌的哈希。
- 解绑时间不得早于绑定时间。

## 3. 账本与生命周期

| 表 | 主键/候选键 | 主要关系与约束 |
|---|---|---|
| `ledgers` | PK `Id` | Owner/删除人/请求人引用 `user_accounts`，均为 RESTRICT |
| `ledger_memberships` | PK `Id`；AK `(LedgerId, Id)` | Ledger CASCADE；User RESTRICT |
| `ledger_invitations` | PK `Id` | Ledger CASCADE；`(LedgerId, InvitedByMembershipId)` CASCADE |
| `ledger_deletion_requests` | PK `Id` | Ledger CASCADE；RequestedByUser RESTRICT |
| `ledger_lifecycle_holds` | PK `Id` | Ledger CASCADE；Created/ReleasedByUser RESTRICT |
| `ledger_ownership_transfers` | PK `Id` | Ledger CASCADE；From/To Membership 复合引用 CASCADE |
| `ledger_purge_records` | PK `Id` | 无外键，用于账本物理清理后的独立运维审计 |

重要约束：

- 同一 `(LedgerId, ActiveUserId)` 最多一条 Active Membership。
- Active Membership 的 `LeftAtUtc` 必须为空；Inactive 必须非空。
- `LeftAtUtc >= JoinedAtUtc`。
- 同一账本最多一条 Pending 删除请求和一条 Pending 所有权转让。
- 所有权转让双方必须是同一账本中的不同 Membership。
- Active hold 不得有释放字段；Released hold 必须记录释放时间与释放人。
- `ledger_purge_records.RequestId` 唯一。

## 4. 账目、付款与分摊

| 表 | 主键/候选键 | 主要关系与约束 |
|---|---|---|
| `expense_entries` | PK `Id`；AK `(LedgerId, Id)` | Ledger CASCADE；Creator Membership 复合引用 CASCADE；Correction 自引用复合 CASCADE |
| `expense_payments` | PK `Id` | Entry 和 Payer Membership 均为复合引用 CASCADE |
| `expense_split_plans` | PK `Id`；AK `(LedgerId, Id)` | Entry 复合引用 CASCADE |
| `split_shares` | PK `Id` | SplitPlan 和 Membership 均为复合引用 CASCADE |
| `approval_requests` | PK `Id` | Ledger、Entry、申请人、审批人和目标成员均受约束 |
| `change_records` | PK `Id` | Entry 复合引用 CASCADE；OperatorUser RESTRICT |
| `exemption_rules` | PK `Id` | Ledger CASCADE；目标 Entry 复合引用 CASCADE；CreatedByUser RESTRICT |
| `rounding_allocation_states` | PK `(LedgerId, UserId)` | Ledger CASCADE；User RESTRICT |

重要约束：

- 账目金额必须 `>= 0.01`。
- 付款金额必须 `> 0`。
- 同一账目、同一付款成员最多一条付款聚合记录。
- 每条账目最多一个 SplitPlan。
- SplitPlan 的分摊人数必须 `> 0`。
- 同一 SplitPlan 中同一 Membership 最多一条 SplitShare。
- SplitShare 金额必须 `>= 0`。
- `ChangeRecord` 的唯一键为 `(LedgerId, EntryId, ChangeNo)`。
- ApprovalRequest 的申请形状必须与 `RequestType` 匹配。
- 同一 Entry 最多一条 Pending 审批申请；同一目标成员最多一条 Pending 备注申请。
- RoundingAllocationState 按账本和用户保存，跨重新加入保留。

## 5. 结算

| 表 | 主键/候选键 | 主要关系与约束 |
|---|---|---|
| `settlement_reports` | PK `Id`；AK `(LedgerId, Id)` | Ledger CASCADE；GeneratedBy Membership 复合引用 CASCADE |
| `settlement_report_entries` | PK `Id` | Report 和 Entry 均为复合引用 CASCADE |
| `settlement_lines` | PK `Id` | Report 和 Membership 均为复合引用 CASCADE |
| `settlement_transfers` | PK `Id` | Report、Debtor、Creditor 均为复合引用 CASCADE |

重要约束：

- `(LedgerId, IdempotencyKey)` 唯一。
- 同一 Entry 最多进入一个结算批次。
- `SettlementReportEntry.AmountCents > 0`，结算时 Entry 版本必须 `>= 0`。
- 同一报告中的同一 Membership 最多一条 SettlementLine。
- 同一报告中的相同债务人和债权人组合最多一条 SettlementTransfer。
- SettlementTransfer 金额必须 `> 0`。
- `SettlementTransfer` 只表示建议支付路径，不保存支付状态。

## 6. 审计、通知与删除记录

| 表 | 主键/候选键 | 主要关系与约束 |
|---|---|---|
| `audit_logs` | PK `Id` | Ledger CASCADE；ActorUser 可空 RESTRICT |
| `notifications` | PK `Id` | Ledger CASCADE；RecipientUser RESTRICT；Entry 复合引用 CASCADE |
| `ledger_purge_records` | PK `Id` | 无外键，永久保留清理事实 |

重要索引：

- `audit_logs(LedgerId, CreatedAtUtc)`
- `audit_logs(ActorUserId, CreatedAtUtc)`
- `audit_logs(TargetType, TargetId)`
- `notifications(RecipientUserId, ReadAtUtc, CreatedAtUtc)`
- `notifications(LedgerId, EntryId)`

## 7. 删除行为

### CASCADE

- Ledger 删除范围：成员、邀请、删除请求、生命周期锁、所有权转让、账目、分摊、审批、修改记录、免审规则、公平状态、结算、审计和通知。
- 账目删除范围：付款、分摊方案、审批、修改记录、结算批次关联、订正子账目和通知。
- 分摊方案删除范围：分摊明细。
- 结算报告删除范围：批次账目关联、成员明细和建议支付路径。

### RESTRICT

- 用户账号不得被直接删除后又破坏历史审计或账本所有权引用。
- `AuditLog.ActorUserId`、`ChangeRecord.OperatorUserId`、通知接收人等历史人物引用使用 RESTRICT。
- `LedgerMembership.UserId` 使用 RESTRICT，成员退出只更新状态和退出时间。

## 8. 查询索引摘要

- 用户：用户名状态、认证绑定状态、最近使用时间。
- 成员：`(LedgerId, UserId, JoinedAtUtc)`、`UserId`。
- 账目：`(LedgerId, OccurredAtUtc)`、`(LedgerId, Status)`、`(LedgerId, CreatorMembershipId)`。
- 审批：`(LedgerId, Status)`、`(LedgerId, EntryId, Status)`、`(LedgerId, TargetMembershipId, Status)`。
- 结算：报告生成时间、幂等键、报告成员、报告账目、债务人与债权人。
- 审计：账本、操作者、目标对象。
- 通知：接收者未读索引、账本账目索引。

## 9. 当前约束边界

- 跨账本引用已由复合外键阻止。
- 金额合计、净额为零、分摊合计等跨行规则仍需应用事务校验。
- 结算与删除通过 `ILedgerWriteLock` 锁定 Ledger 行串行化。
- 普通应用数据库账号不得拥有 DDL 或全库物理删除权限。
