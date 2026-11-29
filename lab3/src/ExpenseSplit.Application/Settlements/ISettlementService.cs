using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Settlements;

namespace ExpenseSplit.Application.Settlements;

public interface ISettlementService
{
    Task<LedgerServiceResult<SettlementDashboardResponse>> GetDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<SettlementPreviewResponse>> GetPreviewAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<IReadOnlyList<SettlementReportSummaryResponse>>> ListReportsAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<SettlementReportResponse>> GetReportAsync(
        Guid ledgerId,
        Guid reportId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<CreateSettlementResponse>> CreateAsync(
        Guid ledgerId,
        Guid userId,
        string idempotencyKey,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}
