namespace ExpenseSplit.Tests.Persistence;

[CollectionDefinition(CollectionName)]
public sealed class MySqlConstraintCollection : ICollectionFixture<MySqlConstraintFixture>
{
    public const string CollectionName = "mysql-constraints";
}
