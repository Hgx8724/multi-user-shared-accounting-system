using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Infrastructure.Authentication;
using ExpenseSplit.Infrastructure.Accounts;
using ExpenseSplit.Infrastructure.Ledgers;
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
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ILedgerService, LedgerService>();

        return services;
    }
}
