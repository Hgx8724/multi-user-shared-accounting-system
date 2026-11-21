namespace ExpenseSplit.Tests.Persistence;

public sealed class MySqlFactAttribute : FactAttribute
{
    private const string ConnectionVariable = "EXPENSE_SPLIT_TEST_MYSQL";

    public MySqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
        {
            Skip = $"Set {ConnectionVariable} to run MySQL integration tests.";
        }
    }
}
