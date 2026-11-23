using System.Net.Http.Json;
using ExpenseSplit.Contracts.Authentication;

namespace ExpenseSplit.Web.Services;

public sealed class AuthApiClient(HttpClient httpClient)
{
    public Task<AuthApiResult> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default) =>
        SendAsync(
            "api/auth/login",
            new LoginRequest(username, password),
            cancellationToken);

    public Task<AuthApiResult> RegisterAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default) =>
        SendAsync(
            "api/auth/register",
            new RegisterRequest(username, password),
            cancellationToken);

    private async Task<AuthApiResult> SendAsync<TRequest>(
        string requestUri,
        TRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                requestUri,
                request,
                cancellationToken);

            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return AuthApiResult.Failure(
                    (int)response.StatusCode,
                    ApiProtocolErrors.UnexpectedRedirect());
            }

            if (response.IsSuccessStatusCode)
            {
                var session = await response.Content.ReadFromJsonAsync<AuthSessionResponse>(
                    cancellationToken);

                return session is null
                    ? AuthApiResult.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "认证服务返回了无效响应"))
                    : AuthApiResult.Success((int)response.StatusCode, session);
            }

            var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(
                cancellationToken);

            return AuthApiResult.Failure(
                (int)response.StatusCode,
                error ?? new ApiErrorResponse(
                    "request_failed",
                    $"认证请求失败（HTTP {(int)response.StatusCode}）"));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AuthApiResult.Failure(
                0,
                new ApiErrorResponse("timeout", "认证服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return AuthApiResult.Failure(
                0,
                new ApiErrorResponse("service_unavailable", "暂时无法连接认证服务"));
        }
        catch (NotSupportedException)
        {
            return AuthApiResult.Failure(
                0,
                new ApiErrorResponse("invalid_response", "认证服务返回了无法解析的数据"));
        }
    }
}

public sealed record AuthApiResult(
    bool Succeeded,
    int StatusCode,
    AuthSessionResponse? Session,
    ApiErrorResponse? Error)
{
    public static AuthApiResult Success(int statusCode, AuthSessionResponse session) =>
        new(true, statusCode, session, null);

    public static AuthApiResult Failure(int statusCode, ApiErrorResponse error) =>
        new(false, statusCode, null, error);
}
