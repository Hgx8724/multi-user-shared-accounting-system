using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Accounts;
using ExpenseSplit.Contracts.Authentication;

namespace ExpenseSplit.Web.Services;

public sealed class AccountApiClient(HttpClient httpClient)
{
    public Task<AccountApiResult<UserProfileResponse>> GetProfileAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<UserProfileResponse>(
            HttpMethod.Get,
            "api/account/profile",
            sessionToken,
            null,
            cancellationToken);

    public Task<AccountOperationApiResult> ChangePasswordAsync(
        string sessionToken,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default) =>
        SendOperationAsync(
            HttpMethod.Post,
            "api/account/change-password",
            sessionToken,
            new ChangePasswordRequest(currentPassword, newPassword),
            cancellationToken);

    public Task<AccountOperationApiResult> LogoutAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendOperationAsync(
            HttpMethod.Post,
            "api/account/logout",
            sessionToken,
            null,
            cancellationToken);

    public Task<AccountApiResult<AccountClosurePreflightResponse>> GetClosurePreflightAsync(
        string sessionToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<AccountClosurePreflightResponse>(
            HttpMethod.Get,
            "api/account/closure-preflight",
            sessionToken,
            null,
            cancellationToken);

    public Task<AccountOperationApiResult> CloseAccountAsync(
        string sessionToken,
        string currentPassword,
        string confirmation,
        CancellationToken cancellationToken = default) =>
        SendOperationAsync(
            HttpMethod.Post,
            "api/account/close",
            sessionToken,
            new CloseAccountRequest(currentPassword, confirmation),
            cancellationToken);

    private async Task<AccountApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = CreateRequest(method, requestUri, sessionToken, body);
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return AccountApiResult<T>.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null
                    ? AccountApiResult<T>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "账户服务返回了无效响应"))
                    : AccountApiResult<T>.Success((int)response.StatusCode, value);
            }

            return AccountApiResult<T>.Failure(
                (int)response.StatusCode,
                await ReadErrorAsync(response, cancellationToken));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AccountApiResult<T>.Failure(
                0,
                new ApiErrorResponse("timeout", "账户服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return AccountApiResult<T>.Failure(
                0,
                new ApiErrorResponse("service_unavailable", "暂时无法连接账户服务"));
        }
    }

    private async Task<AccountOperationApiResult> SendOperationAsync(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = CreateRequest(method, requestUri, sessionToken, body);
            using var response = await httpClient.SendAsync(request, cancellationToken);

            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return AccountOperationApiResult.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            return response.IsSuccessStatusCode
                ? AccountOperationApiResult.Success((int)response.StatusCode)
                : AccountOperationApiResult.Failure(
                    (int)response.StatusCode,
                    await ReadErrorAsync(response, cancellationToken));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AccountOperationApiResult.Failure(
                0,
                new ApiErrorResponse("timeout", "账户服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return AccountOperationApiResult.Failure(
                0,
                new ApiErrorResponse("service_unavailable", "暂时无法连接账户服务"));
        }
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string requestUri,
        string sessionToken,
        object? body)
    {
        var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sessionToken);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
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
                    $"账户请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (NotSupportedException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账户请求失败（HTTP {(int)response.StatusCode}）");
        }
        catch (JsonException)
        {
            return new ApiErrorResponse(
                "request_failed",
                $"账户请求失败（HTTP {(int)response.StatusCode}）");
        }
    }
}

public sealed record AccountApiResult<T>(
    bool Succeeded,
    int StatusCode,
    T? Value,
    ApiErrorResponse? Error)
{
    public static AccountApiResult<T> Success(int statusCode, T value) =>
        new(true, statusCode, value, null);

    public static AccountApiResult<T> Failure(int statusCode, ApiErrorResponse error) =>
        new(false, statusCode, default, error);
}

public sealed record AccountOperationApiResult(
    bool Succeeded,
    int StatusCode,
    ApiErrorResponse? Error)
{
    public static AccountOperationApiResult Success(int statusCode) =>
        new(true, statusCode, null);

    public static AccountOperationApiResult Failure(int statusCode, ApiErrorResponse error) =>
        new(false, statusCode, error);
}
