using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Notifications;

namespace ExpenseSplit.Web.Services;

public sealed class NotificationApiClient(HttpClient httpClient)
{
    public async Task<LedgerApiResult<IReadOnlyList<UserNotificationResponse>>> ListAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/notifications");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sessionToken);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var notifications = await response.Content.ReadFromJsonAsync<List<UserNotificationResponse>>(cancellationToken);
                return notifications is null
                    ? LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Failure(
                        (int)response.StatusCode,
                        new ApiErrorResponse("invalid_response", "通知服务返回了无效响应"))
                    : LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Success(
                        (int)response.StatusCode, notifications);
            }

            var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(cancellationToken)
                ?? new ApiErrorResponse("request_failed", $"通知请求失败（HTTP {(int)response.StatusCode}）");
            return LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Failure((int)response.StatusCode, error);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Failure(
                0, new ApiErrorResponse("timeout", "通知服务响应超时，请稍后重试"));
        }
        catch (HttpRequestException)
        {
            return LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Failure(
                0, new ApiErrorResponse("service_unavailable", "暂时无法连接通知服务"));
        }
        catch (JsonException)
        {
            return LedgerApiResult<IReadOnlyList<UserNotificationResponse>>.Failure(
                0, new ApiErrorResponse("invalid_response", "通知服务返回了无法解析的数据"));
        }
    }
}
