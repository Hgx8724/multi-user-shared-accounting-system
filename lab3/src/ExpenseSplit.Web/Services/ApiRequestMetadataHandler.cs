using System.Diagnostics;
using System.Net.Http.Headers;

namespace ExpenseSplit.Web.Services;

public sealed class ApiRequestMetadataHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Headers.Accept.Count == 0)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        if (!request.Headers.Contains("X-Request-Id"))
        {
            var requestId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
            request.Headers.TryAddWithoutValidation("X-Request-Id", requestId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}

internal static class ApiProtocolErrors
{
    public static ExpenseSplit.Contracts.Authentication.ApiErrorResponse UnexpectedRedirect() =>
        new(
            "unexpected_redirect",
            "API 返回了重定向，请检查 ApiBaseUrl 是否直接指向 HTTPS 地址");
}
