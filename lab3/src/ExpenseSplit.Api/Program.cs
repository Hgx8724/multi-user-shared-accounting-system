using ExpenseSplit.Api.BackgroundServices;
using ExpenseSplit.Infrastructure;
using ExpenseSplit.Infrastructure.Configuration;
using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Api.Authentication;
using Microsoft.AspNetCore.Authentication;

LocalEnvironmentFile.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("ExpenseSplit")
    ?? Environment.GetEnvironmentVariable("EXPENSE_SPLIT_APP_MYSQL")
    ?? throw new InvalidOperationException(
        "Connection string 'ExpenseSplit' is not configured. Use .NET User Secrets, EXPENSE_SPLIT_APP_MYSQL in .env, or ConnectionStrings__ExpenseSplit.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddHostedService<LedgerDeletionWorker>();
builder.Services.AddAuthentication(SessionAuthenticationDefaults.Scheme)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
        SessionAuthenticationDefaults.Scheme,
        null);
builder.Services.AddAuthorization();
builder.Services.AddSingleton<ILedgerMemberDisplayNameResolver, LedgerMemberDisplayNameResolver>();
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
