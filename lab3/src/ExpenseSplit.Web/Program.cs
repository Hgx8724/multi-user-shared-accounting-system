using ExpenseSplit.Web.Components;
using ExpenseSplit.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiBaseUri)
    || apiBaseUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException(
        "Configuration 'ApiBaseUrl' must be an absolute HTTPS URL.");
}

var normalizedApiBaseUri = new Uri($"{apiBaseUri.AbsoluteUri.TrimEnd('/')}/");
builder.Services.AddTransient<ApiRequestMetadataHandler>();

void ConfigureApiClient(HttpClient client)
{
    client.BaseAddress = normalizedApiBaseUri;
    client.Timeout = TimeSpan.FromSeconds(10);
}

builder.Services.AddHttpClient<AuthApiClient>(ConfigureApiClient)
    .AddHttpMessageHandler<ApiRequestMetadataHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<AccountApiClient>(ConfigureApiClient)
    .AddHttpMessageHandler<ApiRequestMetadataHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<LedgerApiClient>(ConfigureApiClient)
    .AddHttpMessageHandler<ApiRequestMetadataHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<NotificationApiClient>(ConfigureApiClient)
    .AddHttpMessageHandler<ApiRequestMetadataHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<SettlementApiClient>(ConfigureApiClient)
    .AddHttpMessageHandler<ApiRequestMetadataHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<AuthSessionStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
