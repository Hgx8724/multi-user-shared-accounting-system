using ExpenseSplit.Application.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExpenseSplit.Infrastructure.Persistence;

internal sealed class MySqlLedgerWriteLock(ExpenseSplitDbContext db) : ILedgerWriteLock
{
    public async Task AcquireAsync(Guid ledgerId, CancellationToken cancellationToken = default)
    {
        if (ledgerId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(nameof(ledgerId));
        }

        var transaction = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("A ledger write lock requires an active database transaction.");

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = "SELECT `Id` FROM `ledgers` WHERE `Id` = @ledgerId FOR UPDATE";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@ledgerId";
        parameter.Value = ledgerId.ToString();
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null or DBNull)
        {
            throw new InvalidOperationException($"Ledger '{ledgerId}' does not exist.");
        }
    }
}
