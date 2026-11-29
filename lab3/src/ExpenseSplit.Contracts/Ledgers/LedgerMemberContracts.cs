using System.ComponentModel.DataAnnotations;

namespace ExpenseSplit.Contracts.Ledgers;

/// <summary>One active member of a ledger.</summary>
public sealed record LedgerMemberResponse(
    Guid MembershipId,
    Guid UserId,
    string Username,
    string? Remark,
    string Role,
    DateTimeOffset JoinedAtUtc);

/// <summary>An active user matching a ledger invitation search.</summary>
public sealed record LedgerMemberCandidateResponse(Guid UserId, string Username);

/// <summary>Payload for inviting an active user to a ledger.</summary>
public sealed record InviteLedgerMemberRequest
{
    [Required, StringLength(32, MinimumLength = 1)]
    public required string Username { get; init; }

    [Required]
    public required string Role { get; init; }
}

/// <summary>Payload for changing an existing ledger member's role.</summary>
public sealed record ChangeLedgerMemberRoleRequest
{
    [Required]
    public required string Role { get; init; }
}
