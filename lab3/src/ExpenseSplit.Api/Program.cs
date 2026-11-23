using ExpenseSplit.Infrastructure;
using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Api.Authentication;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("ExpenseSplit")
    ?? throw new InvalidOperationException(
        "Connection string 'ExpenseSplit' is not configured. Use .NET User Secrets or ConnectionStrings__ExpenseSplit.");

builder.Services.AddInfrastructure(connectionString);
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
