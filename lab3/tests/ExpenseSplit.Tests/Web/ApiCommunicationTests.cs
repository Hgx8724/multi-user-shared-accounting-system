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
