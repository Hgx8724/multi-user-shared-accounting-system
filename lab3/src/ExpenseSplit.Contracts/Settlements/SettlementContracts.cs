using System.ComponentModel.DataAnnotations;

namespace ExpenseSplit.Contracts.Settlements;

/// <summary>One ledger's unsettled expense summary for dashboard display.</summary>
public sealed record SettlementDashboardLedgerResponse(
    Guid LedgerId,
    string LedgerName,
    string Role,
    int PendingEntryCount,
    decimal PendingAmount,
    bool CanSettle);

/// <summary>Settlement summaries for ledgers available to the current user.</summary>
public sealed record SettlementDashboardResponse(
    IReadOnlyList<SettlementDashboardLedgerResponse> Ledgers,
    int TotalPendingEntryCount,
    decimal TotalPendingAmount);

/// <summary>A member's net amount in a settlement preview or report.</summary>
public sealed record SettlementLineResponse(
    Guid MembershipId,
    string DisplayName,
    decimal ShareTotal,
    decimal NetAmount);

/// <summary>A suggested offline payment between two ledger members.</summary>
public sealed record SettlementTransferResponse(
    Guid DebtorMembershipId,
    string DebtorName,
    Guid CreditorMembershipId,
    string CreditorName,
    decimal Amount);

/// <summary>An expense included in a settlement preview or report.</summary>
public sealed record SettlementEntryResponse(
    Guid EntryId,
    string Purpose,
    DateTimeOffset OccurredAtUtc,
    decimal Amount,
    long EntryVersion);

/// <summary>A report preview calculated from unsettled expense snapshots.</summary>
public sealed record SettlementPreviewResponse(
    Guid LedgerId,
    string LedgerName,
    string Role,
    bool CanSettle,
    int EntryCount,
    decimal TotalAmount,
    IReadOnlyList<SettlementLineResponse> Lines,
    IReadOnlyList<SettlementTransferResponse> Transfers,
    IReadOnlyList<SettlementEntryResponse> Entries);

/// <summary>A brief summary of a completed settlement report.</summary>
public sealed record SettlementReportSummaryResponse(
    Guid Id,
    Guid LedgerId,
    string LedgerName,
    string GeneratedByName,
    DateTimeOffset GeneratedAtUtc,
    int EntryCount,
    decimal TotalAmount);

/// <summary>A completed settlement report with frozen entries and payment suggestions.</summary>
public sealed record SettlementReportResponse(
    Guid Id,
    Guid LedgerId,
    string LedgerName,
    string GeneratedByName,
    DateTimeOffset GeneratedAtUtc,
    int EntryCount,
    decimal TotalAmount,
    IReadOnlyList<SettlementLineResponse> Lines,
    IReadOnlyList<SettlementTransferResponse> Transfers,
    IReadOnlyList<SettlementEntryResponse> Entries);

/// <summary>The result of creating a settlement report.</summary>
public sealed record CreateSettlementResponse(
    SettlementReportResponse Report,
    bool AlreadyExisted);

/// <summary>Optional payload for creating a settlement report.</summary>
public sealed record CreateSettlementRequest
{
    [StringLength(64, MinimumLength = 1)]
    public string? IdempotencyKey { get; init; }
}
