using System.Net;
using ExpenseSplit.Web.Services;

namespace ExpenseSplit.Tests.Web;

public sealed class ApiCommunicationTests
{
    [Fact]
    public async Task AuthApiClient_ReportsRedirectAsApiConfigurationError()
    {
        var handler = new CapturingHandler(HttpStatusCode.TemporaryRedirect);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.example.test/")
        };
        var client = new AuthApiClient(httpClient);

        var result = await client.LoginAsync("user", "password");

        Assert.False(result.Succeeded);
        Assert.Equal((int)HttpStatusCode.TemporaryRedirect, result.StatusCode);
        Assert.Equal("unexpected_redirect", result.Error?.Code);
    }

    [Fact]
    public async Task AccountApiClient_PreservesBearerTokenAndReportsRedirect()
    {
        var handler = new CapturingHandler(HttpStatusCode.TemporaryRedirect);
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.example.test/")
        };
        var client = new AccountApiClient(httpClient);

        var result = await client.GetProfileAsync("session-token");

        Assert.False(result.Succeeded);
        Assert.Equal((int)HttpStatusCode.TemporaryRedirect, result.StatusCode);
        Assert.Equal("unexpected_redirect", result.Error?.Code);
        Assert.Equal("Bearer", handler.AuthorizationScheme);
        Assert.Equal("session-token", handler.AuthorizationParameter);
    }

    [Fact]
    public async Task LedgerApiClient_CreateSendsBearerRequestAndParsesCreatedLedger()
    {
        const string ledgerId = "e83704cc-f405-4d7b-bb71-eab62f733902";
        var handler = new JsonResponseHandler(
            HttpStatusCode.Created,
            """{"id":"e83704cc-f405-4d7b-bb71-eab62f733902","name":"Trip","status":"Active","role":"Owner","memberCount":1,"monthlyExpense":0,"createdAtUtc":"2026-11-23T00:00:00Z"}""");
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.example.test/")
        };
        var client = new LedgerApiClient(httpClient);

        var result = await client.CreateAsync("session-token", "Trip");

        Assert.True(result.Succeeded);
        Assert.Equal((int)HttpStatusCode.Created, result.StatusCode);
        Assert.Equal(Guid.Parse(ledgerId), result.Value?.Id);
        Assert.Equal("Trip", result.Value?.Name);
        Assert.Equal("Bearer", handler.AuthorizationScheme);
        Assert.Equal("session-token", handler.AuthorizationParameter);
        Assert.Equal("application/json", handler.ContentType);
    }

    [Fact]
    public async Task ApiRequestMetadataHandler_AddsJsonAcceptAndRequestId()
    {
        var handler = new CapturingHandler(HttpStatusCode.NoContent);
        using var metadataHandler = new ApiRequestMetadataHandler
        {
            InnerHandler = handler
        };
        using var httpClient = new HttpClient(metadataHandler);

        using var response = await httpClient.GetAsync("https://api.example.test/api/account/profile");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("application/json", handler.AcceptMediaType);
        Assert.False(string.IsNullOrWhiteSpace(handler.RequestId));
    }

    private sealed class JsonResponseHandler(HttpStatusCode statusCode, string json) : HttpMessageHandler
    {
        public string? AuthorizationScheme { get; private set; }
        public string? AuthorizationParameter { get; private set; }
        public string? ContentType { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            AuthorizationScheme = request.Headers.Authorization?.Scheme;
            AuthorizationParameter = request.Headers.Authorization?.Parameter;
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            if (request.Content is not null)
            {
                await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class CapturingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public string? AuthorizationScheme { get; private set; }
        public string? AuthorizationParameter { get; private set; }
        public string? AcceptMediaType { get; private set; }
        public string? RequestId { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            AuthorizationScheme = request.Headers.Authorization?.Scheme;
            AuthorizationParameter = request.Headers.Authorization?.Parameter;
            AcceptMediaType = request.Headers.Accept.FirstOrDefault()?.MediaType;
            RequestId = request.Headers.TryGetValues("X-Request-Id", out var values)
                ? values.FirstOrDefault()
                : null;

            return Task.FromResult(new HttpResponseMessage(statusCode));
        }
    }
}
