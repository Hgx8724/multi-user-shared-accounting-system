using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseSplit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<ExpenseSplitDbContext>(options =>
            options.UseMySQL(connectionString));

        services.AddScoped<ILedgerWriteLock, MySqlLedgerWriteLock>();

        return services;
    }
}
