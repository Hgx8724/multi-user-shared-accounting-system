using ExpenseSplit.Infrastructure.Configuration;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExpenseSplit.Api.Persistence;

public sealed class ExpenseSplitDbContextFactory : IDesignTimeDbContextFactory<ExpenseSplitDbContext>
{
    public ExpenseSplitDbContext CreateDbContext(string[] args)
    {
        LocalEnvironmentFile.Load();
        if (Environment.GetEnvironmentVariable("EXPENSE_SPLIT_MIGRATION_MYSQL") is { Length: > 0 } migrationConnectionString)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__ExpenseSplit", migrationConnectionString);
        }

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ExpenseSplit")
            ?? "Server=localhost;Port=3306;Database=expense_split;User=expense_split;Password=design_time_only;";

        var options = new DbContextOptionsBuilder<ExpenseSplitDbContext>()
            .UseMySQL(connectionString)
            .Options;

        return new ExpenseSplitDbContext(options);
    }
}
