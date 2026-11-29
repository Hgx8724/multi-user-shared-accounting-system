# MySQL Database Setup

## Prerequisites

- MySQL Community Server 8.0 or later.
- The `expense_split` database and a dedicated application user.
- .NET SDK 10 or later and the `dotnet-ef` 10.x tool.

## Configure Web-to-API Communication

The Web application requires `ApiBaseUrl` to be an absolute HTTPS URL. Development uses `https://localhost:7198` from `appsettings.Development.json`; use the API `https` launch profile and trust the local ASP.NET Core development certificate. HTTP is redirected to HTTPS, and Web API clients do not follow redirects so a misconfigured API URL is reported instead of silently dropping request headers.

For deployment, provide the API's HTTPS origin through configuration, for example `ApiBaseUrl=https://api.example.com`. Do not configure an HTTP URL. The Web application and API should each terminate HTTPS at their respective public entry points; internal service-to-service traffic should also use TLS unless it is protected by a trusted private network policy.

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

## Configure Local Connection Strings

For local development, copy the repository-root `.env.example` to `.env` and replace the placeholder passwords. `.env` is ignored by Git. The API loads `EXPENSE_SPLIT_APP_MYSQL` when launched from Visual Studio, EF tooling prefers `EXPENSE_SPLIT_MIGRATION_MYSQL`, and the test assembly loads `EXPENSE_SPLIT_TEST_MYSQL` automatically. Explicit .NET configuration (including User Secrets and environment variables) takes precedence over the API fallback from `.env`.

```powershell
Copy-Item .env.example .env
```

Use the migration account only for schema changes; the API uses the application account. For deployed environments, use a secret manager or set `ConnectionStrings__ExpenseSplit` directly, and do not deploy `.env`.

```text
ConnectionStrings__ExpenseSplit=Server=...;Port=3306;Database=expense_split;User ID=...;Password=...;
```

## Alternative: Configure The Connection String Without `.env`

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

The complete development schema is represented by the single `InitialMySqlSchema` migration in `src/ExpenseSplit.Infrastructure/Persistence/Migrations`. It includes username reuse after account closure and the ledger deletion idempotency columns. Create a fresh database before applying it; this consolidated baseline is for new databases and does not upgrade databases that recorded the removed `AddLedgerDeletionIdempotency` migration.

First create an empty database using the SQL in [Create The Database](#create-the-database). Then run the migration against that database. Set the migration connection string to the newly created database; use a migration account with schema privileges.

```powershell
cd lab3
$env:EXPENSE_SPLIT_MIGRATION_MYSQL = "Server=localhost;Port=3306;Database=expense_split;User ID=expense_split_app;Password=<your-password>;"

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

After applying the initial migration, `__EFMigrationsHistory` should contain only `20261129115716_InitialMySqlSchema`. The database should contain 26 application tables. `user_accounts.ActiveNormalizedUsername` is unique for non-Closed accounts and `NULL` for Closed accounts, so completed account closure releases the username without deleting the historical user. `ledger_memberships` represents one join tenure and allows only one Active membership per ledger and user. `ledger_deletion_requests` contains `IdempotencyKey` and `CancellationIdempotencyKey` with unique composite indexes. Lifecycle holds and ownership transfers are persisted in their own tables. All ledger-scoped child tables use `(LedgerId, business ID)` composite foreign keys to prevent cross-ledger references.

## Run MySQL Constraint Tests

The integration tests drop and recreate the configured database before applying migrations, then drop it again when the fixture finishes. Use only a dedicated disposable test database, such as `expense_split_test` in `.env`. Never point it at development or production data. The test account must be able to create and drop databases; use an isolated local MySQL instance rather than granting these server-level privileges on a shared or production server. With `.env` populated, Visual Studio Test Explorer loads the test connection automatically; the PowerShell assignment below is only needed when using a separate connection for one run.

```powershell
$env:EXPENSE_SPLIT_TEST_MYSQL = "Server=127.0.0.1;Port=3306;Database=expense_split_constraints_test;User ID=test_user;Password=<password>;SslMode=Disabled;"

dotnet test tests/ExpenseSplit.Tests/ExpenseSplit.Tests.csproj `
  --filter "Category=Integration"
```

Without `EXPENSE_SPLIT_TEST_MYSQL`, the integration tests are skipped automatically.
