using System.ComponentModel.DataAnnotations;

namespace ExpenseSplit.Contracts.Ledgers;

/// <summary>Payload for creating or updating an expense entry.</summary>
public sealed record SaveExpenseEntryRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Purpose { get; init; }

    public required DateTimeOffset OccurredAtUtc { get; init; }

    [Required]
    public required string Category { get; init; }

    [Range(typeof(decimal), "0.01", "92233720368547758.07")]
    public required decimal Amount { get; init; }

    [StringLength(500)]
    public string? Remark { get; init; }

    [Required]
    public required string SplitMethod { get; init; }

    [Required, MinLength(1)]
    public required IReadOnlyList<Guid> ParticipantMembershipIds { get; init; }

    public IReadOnlyList<ManualSplitShareRequest> ManualShares { get; init; } = [];
}

/// <summary>One manually assigned share of an expense.</summary>
public sealed record ManualSplitShareRequest(Guid MembershipId, decimal Amount);

/// <summary>A payer and their contribution to an expense.</summary>
public sealed record ExpensePaymentResponse(Guid MembershipId, string DisplayName, decimal Amount);

/// <summary>A member share in an expense split.</summary>
public sealed record ExpenseShareResponse(Guid MembershipId, string DisplayName, decimal Amount);

/// <summary>A reviewable approval request for an expense entry.</summary>
public sealed record ExpenseApprovalResponse(
    Guid Id,
    string RequestType,
    string Status,
    Guid ApplicantMembershipId,
    string ApplicantName,
    DateTimeOffset SubmittedAtUtc,
    string? ReviewRemark,
    SaveExpenseEntryRequest? ProposedEntry);

/// <summary>A previous change made to an expense entry.</summary>
public sealed record ExpenseChangeResponse(
    DateTimeOffset ChangedAtUtc,
    string OperatorName,
    string BeforeSnapshot,
    string AfterSnapshot);

/// <summary>An expense entry and its payment, split, and approval details.</summary>
public sealed record ExpenseEntryResponse(
    Guid Id,
    Guid CreatorMembershipId,
    string CreatorName,
    string Purpose,
    DateTimeOffset OccurredAtUtc,
    string Category,
    decimal Amount,
    string? Remark,
    string Status,
    DateTimeOffset CreatedAtUtc,
    long Version,
    IReadOnlyList<ExpensePaymentResponse> Payments,
    string? SplitMethod,
    IReadOnlyList<ExpenseShareResponse> Shares,
    IReadOnlyList<ExpenseApprovalResponse> Approvals,
    IReadOnlyList<ExpenseChangeResponse> Changes);

/// <summary>A request to approve or reject a pending expense change.</summary>
public sealed record ReviewExpenseApprovalRequest
{
    [Required]
    public required string Decision { get; init; }

    [StringLength(500)]
    public string? Remark { get; init; }
}
