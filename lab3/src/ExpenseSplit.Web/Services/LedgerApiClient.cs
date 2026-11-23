using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Ledgers;

namespace ExpenseSplit.Web.Services;

public sealed class LedgerApiClient(HttpClient httpClient)
{
    public Task<LedgerApiResult<IReadOnlyList<LedgerSummaryResponse>>> ListAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LedgerSummaryResponse>>(
            HttpMethod.Get,
            "api/ledgers",
            sessionToken,
            null,
            cancellationToken);

    public Task<LedgerApiResult<LedgerSummaryResponse>> CreateAsync(
        string sessionToken,
        string name,
        CancellationToken cancellationToken = default) =>
        SendAsync<LedgerSummaryResponse>(
            HttpMethod.Post,
            "api/ledgers",
            sessionToken,
            new CreateLedgerRequest(name),
            cancellationToken);

    private async Task<LedgerApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sessionToken);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return LedgerApiResult<T>.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                    return value is null
                        ? LedgerApiResult<T>.Failure(
                            (int)response.StatusCode,
                            new ApiErrorResponse("invalid_response", "账本服务返回了无效响应"))
                        : LedgerApiResult<T>.Success((int)response.StatusCode, value);
                }
                catch (JsonException)
                {
                    return LedgerApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "账本服务返回了无法解析的数据"));
                }
                catch (NotSupportedException)
                {
                    return LedgerApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "账本服务返回了无法解析的数据"));
                }
            }

            return LedgerApiResult<T>.Failure(
                (int)response.StatusCode,
                await ReadErrorAsync(response, cancellationToken));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LedgerApiResult<T>.Failure(
                0,
                new ApiErrorResponse("timeout", "账本服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return LedgerApiResult<T>.Failure(
                0,
                new ApiErrorResponse("service_unavailable", "暂时无法连接账本服务"));
        }
    }

    private static async Task<ApiErrorResponse> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken)
                ?? new ApiErrorResponse(
                    "request_failed",
                    $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (NotSupportedException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (JsonException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账本请求失败（HTTP {(int)response.StatusCode}）");
        }
    }
}

public sealed record LedgerApiResult<T>(
    bool Succeeded,
    int StatusCode,
    T? Value,
    ApiErrorResponse? Error)
{
    public static LedgerApiResult<T> Success(int statusCode, T value) =>
        new(true, statusCode, value, null);

    public static LedgerApiResult<T> Failure(int statusCode, ApiErrorResponse error) =>
        new(false, statusCode, default, error);
}
