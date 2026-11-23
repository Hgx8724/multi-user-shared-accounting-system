using System.Runtime.CompilerServices;
using ExpenseSplit.Infrastructure.Configuration;

namespace ExpenseSplit.Tests.Persistence;

internal static class LocalEnvironmentFileBootstrap
{
    [ModuleInitializer]
    internal static void Initialize() => LocalEnvironmentFile.Load();
}
