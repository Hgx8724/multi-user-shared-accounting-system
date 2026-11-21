# MySQL Database Setup

## Prerequisites

- MySQL Community Server 8.0 or later.
- The `expense_split` database and a dedicated application user.
- .NET SDK 10 or later and the `dotnet-ef` 10.x tool.

## Create The Database

Run the following statements as a MySQL administrator. Replace the placeholder password before executing them.

```sql
CREATE DATABASE IF NOT EXISTS expense_split
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;

CREATE USER IF NOT EXISTS 'expense_split_app'@'localhost'
    IDENTIFIED BY '<set-a-strong-password>';

GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, DROP, REFERENCES
    ON expense_split.* TO 'expense_split_app'@'localhost';

FLUSH PRIVILEGES;
```

Use a separate database such as `expense_split_test` for integration tests. Do not point automated tests at the development database.

## Configure The Connection String

Store the credential outside the repository with .NET User Secrets.

```powershell
cd lab3

dotnet user-secrets set "ConnectionStrings:ExpenseSplit" `
  "Server=localhost;Port=3306;Database=expense_split;User=expense_split_app;Password=<password>;" `
  --project src/ExpenseSplit.Api/ExpenseSplit.Api.csproj
```

For deployed environments, set the environment variable instead:

```text
ConnectionStrings__ExpenseSplit=Server=...;Port=3306;Database=expense_split;User=...;Password=...;
```

## Apply Migrations

The initial migration is stored in `src/ExpenseSplit.Infrastructure/Persistence/Migrations`.

```powershell
cd lab3

dotnet ef database update `
  --project src/ExpenseSplit.Infrastructure/ExpenseSplit.Infrastructure.csproj `
  --startup-project src/ExpenseSplit.Api/ExpenseSplit.Api.csproj `
  --context ExpenseSplitDbContext
```

To generate a deployment SQL script without connecting to a database:

```powershell
dotnet ef migrations script `
  --project src/ExpenseSplit.Infrastructure/ExpenseSplit.Infrastructure.csproj `
  --startup-project src/ExpenseSplit.Api/ExpenseSplit.Api.csproj `
  --context ExpenseSplitDbContext `
  --output database/initial_schema.sql
```

The generated script is not idempotent. Run it once against a new database, or prefer `dotnet ef database update` for normal development.

## Verify

After applying all migrations, `__EFMigrationsHistory` should contain the initial schema, `RemoveSettlementTransferStatus`, `AddSettlementReportEntry`, `MergeMembershipPeriodIntoLedgerMembership`, `AddLedgerLifecycleControls`, and `AddLedgerScopedCompositeForeignKeys`. The database should contain 26 application tables. `ledger_memberships` represents one join tenure and allows only one Active membership per ledger and user. Lifecycle holds and ownership transfers are persisted in their own tables. All ledger-scoped child tables use `(LedgerId, business ID)` composite foreign keys to prevent cross-ledger references.

## Run MySQL Constraint Tests

The integration tests drop and recreate the configured database to verify the real migration and database constraints.
Use a dedicated test database only. Never point this variable at a development or production database.

```powershell
$env:EXPENSE_SPLIT_TEST_MYSQL = "Server=127.0.0.1;Port=3306;Database=expense_split_constraints_test;User ID=test_user;Password=<password>;SslMode=Disabled;"

dotnet test tests/ExpenseSplit.Tests/ExpenseSplit.Tests.csproj `
  --filter "Category=Integration"
```

Without `EXPENSE_SPLIT_TEST_MYSQL`, the integration tests are skipped automatically.
