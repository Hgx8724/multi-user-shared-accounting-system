using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

public sealed class MySqlConstraintFixture : IAsyncLifetime
{
    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        _connectionString = Environment.GetEnvironmentVariable("EXPENSE_SPLIT_TEST_MYSQL") ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return;
        }

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return;
        }

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    public ExpenseSplitDbContext CreateContext()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException("EXPENSE_SPLIT_TEST_MYSQL is not configured.");
        }

        var options = new DbContextOptionsBuilder<ExpenseSplitDbContext>()
            .UseMySQL(_connectionString)
            .Options;

        return new ExpenseSplitDbContext(options);
    }
}
