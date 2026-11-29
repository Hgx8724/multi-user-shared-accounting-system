using System.Runtime.CompilerServices;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public interface ILedgerMemberService
{
    Task<LedgerServiceResult<IReadOnlyList<LedgerMemberResponse>>> ListMembersAsync(
        Guid ledgerId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<IAsyncEnumerable<LedgerMemberCandidateResponse>>> SearchCandidatesAsync(
        Guid ledgerId,
        Guid actorUserId,
        string query,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<LedgerMemberResponse>> InviteAsync(
        Guid ledgerId,
        Guid actorUserId,
        string username,
        string role,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<bool>> ChangeRoleAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        string role,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<bool>> RemoveAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<bool>> TransferOwnershipAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}
